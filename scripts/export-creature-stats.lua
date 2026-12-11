-- Run in DFHack with a loaded world:
-- export-creature-stats "C:/Exports/region1-00100-01-01-creature-stats.json"
local json = require('json')
local args = {...}
if not dfhack.isWorldLoaded() then qerror('No world loaded') end
local path = args[1]
if not path or not path:match('%-creature%-stats%.json$') then
    qerror('Provide the exact Legends export prefix followed by -creature-stats.json')
end
local result = {schema_version = 1, game_version = dfhack.getDFVersion(), creatures = {}}
for raceIndex, creature in ipairs(df.global.world.raws.creatures.all) do
    local entry = {creature_id = creature.creature_id, race_index = raceIndex, castes = {}}
    for casteIndex, caste in ipairs(creature.caste) do
        table.insert(entry.castes, {
            caste_id = caste.caste_id, caste_index = casteIndex,
            description = caste.description,
            adult_body_size = caste.misc.adult_size,
            native_army_strength = caste.misc.army_strength
        })
    end
    table.insert(result.creatures, entry)
end
-- Historical figures retain an abstract inventory profile even when no unit is loaded.
-- Do not read inactive specific-item arrays or interpret cached IP as up-to-date.
local equipment = {}
for _, hf in ipairs(df.global.world.history.figures) do
    local p = hf.info and hf.info.books
    if p then
        local entry = {
            hf_id = hf.id, profession_id = hf.profession,
            specific_items = p.flags.specific_items,
            use_average_equipment_quality = p.flags.use_average_equipment_quality,
            use_mythical_substances = p.flags.use_mythical_substances,
            material_bonus = p.army_strength_material_bonus,
            average_quality = p.average_equipment_quality,
            equip_add = p.equip_add,
            cached_material_ip = hf.gen_material_skill_ip_sum,
            cached_defensive_ip = hf.defensive_skill_ip_sum
        }
        if entry.specific_items then
            entry.slots = {}
            for i = 0, 12 do
                table.insert(entry.slots, {
                    category = df.inventory_profile_skill_type[i],
                    material_strength = p.invp_mat_strength[i],
                    cached_skill_ip = p.invp_skill_ip[i]
                })
            end
        end
        table.insert(equipment, entry)
    end
end
if #equipment > 0 then result.equipment_profiles = equipment end
-- Account balances are abstract funds, not the value of physical possessions.
-- Entity accounts are documented as worldgen-only/unsaved; export raw values
-- for inspection, not as a reliable measure of civilization net worth.
local personal, entities = {}, {}
local function read_balance(read)
    local ok, value = pcall(read)
    if ok and type(value) == 'number' and value == math.floor(value) then return value end
    return nil
end
for _, hf in ipairs(df.global.world.history.figures) do
    local skills = hf.info and hf.info.skills
    if skills then
        local value = read_balance(function() return skills.account_balance end)
        if value ~= nil then table.insert(personal, {hf_id = hf.id, balance = value, civ_id = hf.civ_id}) end
    end
end
for _, entity in ipairs(df.global.world.entities.all) do
    local value = read_balance(function() return entity.account end)
    if value ~= nil then table.insert(entities, {entity_id = entity.id, balance = value}) end
end
if #personal > 0 then result.personal_accounts = personal end
if #entities > 0 then result.entity_accounts = entities end
print(('Read %d personal and %d raw entity accounts (worldgen-only/unsaved)'):format(#personal, #entities))
-- Trade and gamble events contain actual signed changes, unlike intrigue
-- relationship events, which identify participants but not payment amounts.
local transactions = {}
local trade = df.history_event_tradest
local gamble = df.history_event_gamblest
if trade and gamble then
    for _, ev in ipairs(df.global.world.history.events) do
        if trade:is_instance(ev) then
            table.insert(transactions, {event_id = ev.id, hf_id = ev.hf, year = ev.year,
                kind = 'trade', delta = ev.account_shift, entity_id = ev.entity,
                source_site_id = ev.source_site, destination_site_id = ev.dest_site})
        elseif gamble:is_instance(ev) then
            table.insert(transactions, {event_id = ev.id, hf_id = ev.hf, year = ev.year,
                kind = 'gambling', delta = ev.account_after - ev.account_before,
                source_site_id = ev.site})
        end
    end
    -- Explicit availability distinguishes a complete empty event scan from an old export.
    result.money_events_available = true
    if #transactions > 0 then result.money_events = transactions end
end
print(('Read %d trade and gambling history records'):format(#transactions))
-- Export only the public journal and summary, never processed/baseline maps.
-- The envelope is present even if neither script has been run.
local inheritance = {version=1}
local backfill = dfhack.persistent.getWorldData('legendsviewer/economy-inheritance-backfill/v1')
if backfill then
    inheritance.backfill = {version=backfill.version, year=backfill.year, stats=backfill.stats}
    if backfill.account_changes and #backfill.account_changes > 0 then
        inheritance.backfill.account_changes = backfill.account_changes
    end
end
local live = dfhack.persistent.getWorldData('legendsviewer/economy-inheritance/v1')
if live then
    local entry = {version=live.version, mode=live.mode, enabled=live.enabled,
        start_year=live.start_year, estates=live.estates, distributed=live.distributed,
        retained=live.retained}
    if live.recent and #live.recent > 0 then
        entry.recent = {}
        for _, row in ipairs(live.recent) do
            local estate = {hf_id=row.hf_id, death_year=row.death_year, death_seconds=row.death_seconds,
                estate_amount=row.estate, distributed=row.distributed, retained=row.retained}
            if row.recipients and #row.recipients > 0 then estate.recipients = row.recipients end
            entry.recent[#entry.recent+1] = estate
        end
    end
    inheritance.live = entry
end
result.inheritance = inheritance
print(('Inheritance export: historical backfill %s; live %s'):format(
    backfill and 'applied' or 'not applied', live and live.mode or 'not initialized'))
local file, err = io.open(path, 'w')
if not file then qerror(tostring(err)) end
file:write(json.encode(result))
file:close()
print(('Exported %d creature raws and %d historical figure equipment profiles to %s'):format(#result.creatures, #equipment, path))
