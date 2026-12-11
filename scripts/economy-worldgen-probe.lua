-- Read-only startup probe for DFHack callbacks during world generation.
-- economy-worldgen-probe start | stop | status
--@ module = true
probe_timer = probe_timer or nil
probe_samples = probe_samples or 0
probe_last = probe_last or nil
probe_active = probe_active or false
local function stop()
    probe_active = false
    if probe_timer then dfhack.timeout_active(probe_timer,nil) end
    probe_timer = nil
end

local function sample()
    local screen = dfhack.gui.getCurViewscreen()
    local focus = dfhack.gui.getCurFocus() or 'unknown'
    local is_gen = screen and df.viewscreen_new_regionst and df.viewscreen_new_regionst:is_instance(screen)
    if not is_gen then
        probe_last = nil
        return
    end
    local w = df.global.world
    if not w then return end
    local h = w.history
    local now = {year=df.global.cur_year, tick=df.global.cur_year_tick,
        frame=w.frame_counter, events=#h.events, figures=#h.figures,
        next_id=df.global.hist_event_next_id, loaded=dfhack.isWorldLoaded()}
    local old = probe_last
    -- Avoid traversing the full history. Count newly appended death records,
    -- with a bounded scan; mark counts as lower bounds if capped.
    if not old or now.year ~= old.year or now.next_id ~= old.next_id or now.loaded ~= old.loaded then
        local deaths, examined, cap = 0, 0, 10000
        if old and now.next_id >= old.next_id then
            for i=#h.events-1,0,-1 do
                local e=h.events[i]
                if e.id < old.next_id or examined >= cap then break end
                examined=examined+1
                if df.history_event_hist_figure_diedst:is_instance(e) then deaths=deaths+1 end
            end
        end
        probe_samples=probe_samples+1
        print(('[worldgen probe] focus=%s loaded=%s year=%s tick=%s frame=%s events=%d figures=%d next_event=%s new_deaths=%d%s')
            :format(focus,tostring(now.loaded),tostring(now.year),tostring(now.tick),tostring(now.frame),
                now.events,now.figures,tostring(now.next_id),deaths,examined>=cap and '+' or ''))
    end
    probe_last = now
end
local function schedule()
    if not probe_active then return end
    probe_timer=dfhack.timeout(30,'frames',function()
        probe_timer=nil
        local ok,err=pcall(sample)
        if not ok then
            dfhack.printerr('[worldgen probe] stopped: '..tostring(err))
            stop()
            return
        end
        schedule()
    end)
end
if dfhack_flags.module then return end
local args={...}
local command=args[1] or 'status'
if command=='start' then
    stop()
    probe_active=true
    probe_last=nil
    schedule()
    print('Read-only worldgen probe started; generate a test world.')
elseif command=='stop' then
    stop()
    print('Worldgen probe stopped.')
elseif command=='status' then
    print(('Worldgen probe %s; %d samples logged.'):format(probe_active and 'active' or 'inactive',probe_samples))
else
    qerror('economy-worldgen-probe start | stop | status')
end
