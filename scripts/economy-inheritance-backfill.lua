-- Retroactive, one-time inheritance of remaining historical account balances.
-- economy-inheritance-backfill audit | apply | status
--@ module = true
local KEY = 'legendsviewer/economy-inheritance-backfill/v1'
local LIVE_KEY = 'legendsviewer/economy-inheritance/v1'
local LIMIT = 2147483647

local function profile(hf)
    return hf and hf.info and hf.info.skills
end

-- Negative birth years can be valid (pre-world figures). Only death year -1
-- denotes living figures; unknown/ambiguous same-year dates are conservative.
local function before(y1, s1, y2, s2)
    if y1 ~= y2 then return y1 < y2 end
    return s1 >= 0 and s2 >= 0 and s1 < s2
end

local function alive_at(relative, estate)
    local born = relative.born_year < estate.died_year or
        (relative.born_year == estate.died_year and relative.born_seconds >= 0 and
         estate.died_seconds >= 0 and relative.born_seconds <= estate.died_seconds)
    return born and (relative.died_year == -1 or
        before(estate.died_year, estate.died_seconds, relative.died_year, relative.died_seconds))
end

local function ordered_ids(set)
    local ids = {}
    for id, active in pairs(set) do if active then ids[#ids+1] = id end end
    table.sort(ids)
    return ids
end

-- Replay the same succession rules on a virtual balance sheet. Each deceased
-- account is considered once, in chronological order. An intermediate heir
-- receives funds before their own estate is considered. No writes occur here.
-- Pure function, also exercised by the standalone tests.
function plan_estates(estates, balances, relatives, split)
    local virtual, original = {}, {}
    for id, amount in pairs(balances) do virtual[id], original[id] = amount, amount end
    local stats = {positive_estates=0, transfers=0, gross_hops=0, final_living=0,
        dead_decrease=0, dead_increase=0, changes=0, living_recipients=0}
    local dead = {}
    for _, id in ipairs(estates) do dead[id] = true end
    for _, id in ipairs(estates) do
        local amount = virtual[id]
        if amount and amount > 0 then
            stats.positive_estates = stats.positive_estates + 1
            local spouses, children = relatives(id)
            for _, share in ipairs(split(amount, spouses, children)) do
                local target = virtual[share.id]
                if target ~= nil and share.id ~= id then
                    local payment = math.min(share.amount, math.max(0, LIMIT - target))
                    if payment > 0 then
                        virtual[id] = virtual[id] - payment
                        virtual[share.id] = target + payment
                        stats.transfers = stats.transfers + 1
                        stats.gross_hops = stats.gross_hops + payment
                    end
                end
            end
        end
    end
    local changes, net = {}, 0
    for id, amount in pairs(virtual) do
        local delta = amount - original[id]
        if delta ~= 0 then
            changes[#changes+1] = {id=id, before=original[id], after=amount}
            net = net + delta
            if dead[id] then
                if delta < 0 then stats.dead_decrease = stats.dead_decrease - delta
                else stats.dead_increase = stats.dead_increase + delta end
            else
                stats.final_living = stats.final_living + delta
                stats.living_recipients = stats.living_recipients + 1
            end
        end
    end
    assert(net == 0, 'Inheritance plan does not conserve funds')
    assert(stats.dead_decrease - stats.dead_increase == stats.final_living, 'Invalid final inheritance totals')
    table.sort(changes, function(a,b) return a.id < b.id end)
    stats.changes = #changes
    return changes, stats
end

local function new_context()
    local figures, estates, balances = {}, {}, {}
    local children, spouses, marriage = {}, {}, {}
    for _, hf in ipairs(df.global.world.history.figures) do
        figures[hf.id] = hf
        if hf.died_year ~= -1 then
            estates[#estates+1] = hf.id
        end
        local p = profile(hf)
        if p then balances[hf.id] = p.account_balance end
    end
    table.sort(estates, function(a,b)
        local x,y = figures[a],figures[b]
        if x.died_year ~= y.died_year then return x.died_year < y.died_year end
        if x.died_seconds ~= y.died_seconds then return x.died_seconds < y.died_seconds end
        return a < b
    end)

    local function mark(map, owner, heir)
        local a,b = figures[owner],figures[heir]
        if not a or not b or owner == heir or a.died_year == -1 or not alive_at(b,a) then return end
        map[owner] = map[owner] or {}
        map[owner][heir] = true
    end
    -- Parent/child links can be one-sided. Use both directions. Treat present
    -- and deceased-spouse links as inferred historical evidence, not divorce.
    for _, hf in pairs(figures) do
        for _, link in ipairs(hf.histfig_links) do
            local id = link.target_hf
            if df.histfig_hf_link_childst:is_instance(link) then
                mark(children,hf.id,id)
            elseif df.histfig_hf_link_motherst:is_instance(link) or df.histfig_hf_link_fatherst:is_instance(link) then
                mark(children,id,hf.id)
            elseif df.histfig_hf_link_spousest:is_instance(link) or df.histfig_hf_link_deceased_spousest:is_instance(link) then
                mark(spouses,hf.id,id)
                mark(spouses,id,hf.id)
            end
        end
    end

    -- Recover historical spouses even if their current link was later
    -- removed. For each possible estate/heir pair, only the last observed
    -- marriage-link add/remove at or before the death is relevant.
    local function marriage_event(owner, heir, ev, active)
        local a,b = figures[owner],figures[heir]
        if not a or not b or owner == heir or a.died_year == -1 or not alive_at(b,a) then return end
        if ev.year > a.died_year or (ev.year == a.died_year and
            (ev.seconds < 0 or a.died_seconds < 0 or ev.seconds > a.died_seconds)) then return end
        marriage[owner] = marriage[owner] or {}
        local last = marriage[owner][heir]
        if not last or ev.year > last.year or
           (ev.year == last.year and (ev.seconds > last.seconds or
           (ev.seconds == last.seconds and ev.id > last.id))) then
            marriage[owner][heir] = {year=ev.year,seconds=ev.seconds,id=ev.id,active=active}
        end
    end
    for _, ev in ipairs(df.global.world.history.events) do
        local add = df.history_event_add_hf_hf_linkst:is_instance(ev)
        local remove = not add and df.history_event_remove_hf_hf_linkst:is_instance(ev)
        if add or remove then
            local kind = tostring(df.histfig_hf_link_type[ev.type]):lower()
            if kind == 'spouse' then
                marriage_event(ev.hf,ev.hf_target,ev,add)
                marriage_event(ev.hf_target,ev.hf,ev,add)
            end
        end
    end
    local inferred = 0
    for owner, links in pairs(spouses) do
        for heir in pairs(links) do
            if not (marriage[owner] and marriage[owner][heir]) then inferred = inferred + 1 end
        end
    end
    for owner, links in pairs(marriage) do
        spouses[owner] = spouses[owner] or {}
        for heir, last in pairs(links) do spouses[owner][heir] = last.active end
    end

    local function relatives(id)
        local s, c = spouses[id] or {}, children[id] or {}
        local distinct_children = {}
        for child in pairs(c) do if not s[child] then distinct_children[child] = true end end
        return ordered_ids(s), ordered_ids(distinct_children)
    end
    return estates, balances, relatives, inferred
end

local function show(s)
    print(('Historical inheritance: %d positive estates considered, %d transfer hops (%d gross funds).')
        :format(s.positive_estates,s.transfers,s.gross_hops))
    print(('Final result: %d moved to %d living recipients; %d net decreases / %d net increases among deceased accounts.')
        :format(s.final_living,s.living_recipients,s.dead_decrease,s.dead_increase))
    print(('Changed accounts: %d. Historical spouse candidates inferred without a surviving marriage event: %d.')
        :format(s.changes,s.inferred_spouses))
end

if dfhack_flags.module then return end
local args = {...}
local command = args[1] or 'audit'
if command == 'help' or command == '--help' then
    print('economy-inheritance-backfill [audit|apply|status]')
    print('Run before activating economy-inheritance apply. Audit is the default; apply is one-time per save.')
    return
end
if not dfhack.isWorldLoaded() then qerror('Load a world first.') end
local done = dfhack.persistent.getWorldData(KEY)
if done then
    if done.version ~= 1 then qerror('Unknown backfill state version.') end
    print('Historical backfill has already been applied in this world. No additional transfers made.')
    show(done.stats)
    return
end
if command == 'status' then print('Historical backfill has not been applied.'); return end
if command ~= 'audit' and command ~= 'apply' then qerror('Choose audit, apply or status.') end
local live = dfhack.persistent.getWorldData(LIVE_KEY)
if live and (live.ever_applied or live.mode == 'apply') then
    qerror('Backfill must precede live inheritance apply, to avoid paying already settled estates.')
end

local estates, balances, relatives, inferred = new_context()
local split = reqscript('economy-inheritance').split_estate
local changes, stats = plan_estates(estates,balances,relatives,split)
stats.inferred_spouses = inferred
show(stats)
if command == 'audit' then
    print('Audit only; no balances or persistent backfill state changed.')
    return
end
-- Check all affected records against the snapshot before the first mutation.
-- All writes and the persistent marker are synchronous; no intermediate
-- state is exposed to the ongoing native simulation.
for _, row in ipairs(changes) do
    local p = profile(df.historical_figure.find(row.id))
    if not p or p.account_balance ~= row.before then qerror('Account changed while planning; no transfers made.') end
end
local written = {}
local ok, err = pcall(function()
    for _, row in ipairs(changes) do
        local p = profile(df.historical_figure.find(row.id))
        p.account_balance = row.after
        written[#written+1] = row
    end
    -- Keep a bounded sample of the largest net account changes for diagnostics.
    -- This is not a complete per-transfer historical ledger.
    local sample, gains, losses = {}, {}, {}
    for _, row in ipairs(changes) do
        local target = row.after > row.before and gains or losses
        target[#target+1] = row
    end
    local function append_top(rows)
        table.sort(rows, function(a,b)
            local x,y = math.abs(a.after-a.before),math.abs(b.after-b.before)
            if x ~= y then return x > y end
            return a.id < b.id
        end)
        for i=1,math.min(100,#rows) do
            local row=rows[i]
            sample[#sample+1] = {id=row.id,before=row.before,after=row.after,
                living=df.historical_figure.find(row.id).died_year == -1}
        end
    end
    append_top(gains)
    append_top(losses)
    dfhack.persistent.saveWorldData(KEY,{version=1,year=df.global.cur_year,stats=stats,
        account_changes=sample})
end)
if not ok then
    for _, row in ipairs(written) do
        profile(df.historical_figure.find(row.id)).account_balance = row.before
    end
    error(err)
end
print('Historical inheritance applied. Save the game to persist account changes and the one-time marker.')
