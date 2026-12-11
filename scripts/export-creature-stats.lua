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
local file, err = io.open(path, 'w')
if not file then qerror(tostring(err)) end
file:write(json.encode(result))
file:close()
print(('Exported %d creature raws and %d historical figure equipment profiles to %s'):format(#result.creatures, #equipment, path))
