-- World-wide inheritance of abstract historical-figure account balances.
-- economy-inheritance start audit | start apply | stop | status | run | resume
--@ module = true
local KEY = 'legendsviewer/economy-inheritance/v1'
local LIMIT = 2147483647
local INTERVAL = 1
local RECONCILE_DAYS = 7

-- Keep timer identity in the script environment across command invocations.
timer_id = timer_id or nil

local function world_required()
    if not dfhack.isWorldLoaded() then qerror('Load a world first.') end
end

local function load()
    local s = dfhack.persistent.getWorldData(KEY)
    if s and s.version ~= 1 then qerror('Unsupported inheritance state version; no changes made.') end
    return s
end

local function save(s)
    dfhack.persistent.saveWorldData(KEY, s)
end

local function profile(hf)
    return hf and hf.info and hf.info.skills
end

local function death_key(hf)
    return tostring(hf.id) .. ':' .. tostring(hf.died_year) .. ':' .. tostring(hf.died_seconds)
end

local function sorted_ids(set)
    local ids = {}
    for id in pairs(set) do ids[#ids+1] = id end
    table.sort(ids)
    return ids
end

-- Pure, deterministic allocation. Equal shares; integer remainder goes to
-- lower figure IDs. Never redistributes an unavailable heir's legal share.
function split_estate(amount, spouses, children)
    local shares = {}
    local function distribute(total, ids)
        if #ids == 0 then return end
        local q, r = math.floor(total / #ids), total % #ids
        for i, id in ipairs(ids) do
            shares[#shares+1] = {id=id, amount=q + (i <= r and 1 or 0)}
        end
    end
    if #spouses > 0 and #children > 0 then
        local spouse_total = math.floor(amount / 2)
        distribute(spouse_total, spouses)
        distribute(amount - spouse_total, children)
    elseif #spouses > 0 then
        distribute(amount, spouses)
    else
        distribute(amount, children)
    end
    return shares
end

local function heirs(hf)
    local spouses, children = {}, {}
    for _, link in ipairs(hf.histfig_links) do
        local id = link.target_hf
        if id >= 0 and id ~= hf.id then
            local relative = df.historical_figure.find(id)
            if relative and relative.died_year == -1 then
                if df.histfig_hf_link_spousest:is_instance(link) then
                    spouses[id] = true
                elseif df.histfig_hf_link_childst:is_instance(link) then
                    children[id] = true
                end
            end
        end
    end
    -- Do not pay twice if a corrupt or unusual record lists both roles.
    for id in pairs(spouses) do children[id] = nil end
    return sorted_ids(spouses), sorted_ids(children)
end

local function eligible(s, hf)
    if not hf or hf.died_year < s.start_year then return false end
    local key = death_key(hf)
    return not s.baseline[key] and not s.processed[key]
end

local function record(s, row)
    s.recent[#s.recent+1] = row
    if #s.recent > 100 then table.remove(s.recent, 1) end
end

local function settle(s, hf)
    if not eligible(s, hf) then return end
    local key = death_key(hf)
    local estate = profile(hf)
    if not estate or estate.account_balance <= 0 then
        -- No observable positive estate; do not create funds.
        s.processed[key] = true
        return
    end
    local amount = estate.account_balance
    local spouses, children = heirs(hf)
    local proposed = split_estate(amount, spouses, children)
    local payments, paid = {}, 0
    for _, share in ipairs(proposed) do
        local relative = df.historical_figure.find(share.id)
        local p = profile(relative)
        local transfer = 0
        if p and relative.died_year == -1 then
            -- Leave excess on the estate rather than wrapping int32 or
            -- silently reallocating an heir's share.
            transfer = math.min(share.amount, math.max(0, LIMIT - p.account_balance))
        end
        if transfer > 0 then
            payments[#payments+1] = {id=share.id, amount=transfer, before=p.account_balance, profile=p}
            paid = paid + transfer
        end
    end
    if s.mode == 'apply' and paid > 0 then
        -- All writes occur in one synchronous callback. Undo ordinary Lua
        -- write failures before marking an estate processed.
        local written = {}
        local ok, err = pcall(function()
            for _, p in ipairs(payments) do
                p.profile.account_balance = p.before + p.amount
                written[#written+1] = p
            end
            estate.account_balance = amount - paid
        end)
        if not ok then
            for _, p in ipairs(written) do p.profile.account_balance = p.before end
            estate.account_balance = amount
            error(err)
        end
    end
    local entries = {}
    for _, p in ipairs(payments) do entries[#entries+1] = {hf_id=p.id, amount=p.amount} end
    s.processed[key] = true
    s.estates = s.estates + 1
    s.distributed = s.distributed + paid
    s.retained = s.retained + amount - paid
    record(s, {hf_id=hf.id, death_year=hf.died_year, death_seconds=hf.died_seconds,
        estate=amount, distributed=paid, retained=amount-paid, recipients=entries})
    print(('[inheritance %s] HF %d: estate %d, %s %d, retained %d (%d recipient(s))')
        :format(s.mode, hf.id, amount, s.mode == 'apply' and 'transferred' or 'would transfer',
            paid, amount-paid, #entries))
end

local function initial(mode)
    local s = {version=1, mode=mode, enabled=true, start_year=df.global.cur_year,
        event_cursor=df.global.hist_event_next_id, baseline={}, processed={},
        days=0, estates=0, distributed=0, retained=0, recent={}}
    -- Old deaths are excluded by year. Record same-year deaths existing at
    -- activation without relying on conversion between calendar tick units.
    for _, hf in ipairs(df.global.world.history.figures) do
        if hf.died_year >= s.start_year then s.baseline[death_key(hf)] = true end
    end
    return s
end

local function collect(s, reconcile)
    local found = {}
    local events = df.global.world.history.events
    -- Events are appended in ID order in ordinary DF history. Walk the new
    -- tail only; the periodic figure scan covers missing/culled/out-of-order
    -- events and deaths that have no surviving event record.
    for i = #events-1, 0, -1 do
        local e = events[i]
        if e.id < s.event_cursor then break end
        if df.history_event_hist_figure_diedst:is_instance(e) then
            local hf = df.historical_figure.find(e.victim_hf)
            if eligible(s, hf) then found[hf.id] = hf end
        end
    end
    if reconcile then
        for _, hf in ipairs(df.global.world.history.figures) do
            if eligible(s, hf) then found[hf.id] = hf end
        end
    end
    local list = {}
    for _, hf in pairs(found) do list[#list+1] = hf end
    table.sort(list, function(a,b)
        if a.died_year ~= b.died_year then return a.died_year < b.died_year end
        if a.died_seconds ~= b.died_seconds then return a.died_seconds < b.died_seconds end
        return a.id < b.id
    end)
    return list
end

local function scan(force)
    local s = load()
    if not s or not s.enabled then return end
    local next_id = df.global.hist_event_next_id
    local reconcile = force or s.days + INTERVAL >= RECONCILE_DAYS or next_id < s.event_cursor
    local list = collect(s, reconcile)
    for _, hf in ipairs(list) do
        settle(s, hf)
        -- Persist each completed estate before attempting the next; DFHack
        -- writes world data with the actual save, not on every API call.
        save(s)
    end
    s.event_cursor = next_id
    s.days = reconcile and 0 or s.days + INTERVAL
    save(s)
end

local function cancel()
    if timer_id then dfhack.timeout_active(timer_id, nil) end
    timer_id = nil
end

local function schedule()
    cancel()
    local s = dfhack.isWorldLoaded() and load()
    if not s or not s.enabled then return end
    timer_id = dfhack.timeout(INTERVAL, 'days', function()
        timer_id = nil
        local ok, err = pcall(scan, false)
        if not ok then
            dfhack.printerr('[inheritance] paused after error: ' .. tostring(err))
            return
        end
        schedule()
    end)
end

dfhack.onStateChange.legendsviewer_economy_inheritance = function(code)
    if code == SC_WORLD_UNLOADED then
        cancel()
    elseif code == SC_WORLD_LOADED then
        schedule()
    end
end

local function status(s)
    if not s then print('Inheritance has not been initialized in this world.'); return end
    print(('Inheritance: %s, mode %s, since year %d; %d estates, %d %s, %d retained. Timer %s.')
        :format(s.enabled and 'enabled' or 'paused', s.mode, s.start_year, s.estates,
            s.distributed, s.mode == 'apply' and 'transferred' or 'proposed', s.retained,
            timer_id and 'scheduled' or 'not scheduled'))
    for i = math.max(1, #s.recent-4), #s.recent do
        local row = s.recent[i]
        print(('  HF %d: %d -> %d distributed, %d retained (year %d)')
            :format(row.hf_id, row.estate, row.distributed, row.retained, row.death_year))
    end
end

if dfhack_flags.module then return end
local args = {...}
local command = args[1] or 'status'
if command == 'help' or command == '--help' then
    print('economy-inheritance start [audit|apply] | run | status | stop | resume')
    print('Audit is the default. Apply explicitly changes native personal accounts.')
    return
end
world_required()
local s = load()
if command == 'start' then
    local mode = args[2] or 'audit'
    if mode ~= 'audit' and mode ~= 'apply' then qerror('Choose audit or apply.') end
    local ever_applied = s and (s.ever_applied or s.mode == 'apply')
    if not s or s.mode ~= mode then s = initial(mode) end
    s.ever_applied = ever_applied or mode == 'apply'
    s.enabled = true
    save(s)
    schedule()
    status(s)
elseif command == 'stop' then
    cancel()
    if s then s.enabled = false; save(s) end
    status(s)
elseif command == 'resume' then
    if not s then qerror('Run economy-inheritance start audit first.') end
    s.enabled = true
    save(s)
    schedule()
    status(s)
elseif command == 'run' then
    if not s or not s.enabled then qerror('Start or resume inheritance first.') end
    scan(true)
    schedule()
    status(load())
elseif command == 'status' then
    status(s)
else
    qerror('Unknown command; use economy-inheritance help.')
end
