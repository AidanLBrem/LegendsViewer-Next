dfhack_flags = {module=true}
dfhack = {onStateChange={}}
dofile('scripts/economy-inheritance.lua')
dofile('scripts/economy-inheritance-backfill.lua')
local function plan(ordered, balances, relationships)
    local changes, stats = plan_estates(ordered,balances,function(id)
        local r=relationships[id] or {{},{}}
        return r[1],r[2]
    end,split_estate)
    local actual={}
    for _, row in ipairs(changes) do actual[row.id]=row.after end
    return actual,stats
end
-- One parent, one dead child, one living grandchild; count final funds once.
local a,s=plan({1,2},{[1]=100,[2]=30,[3]=10},{[1]={{},{2}},[2]={{},{3}}})
assert(a[1]==0 and a[2]==0 and a[3]==140)
assert(s.final_living==130 and s.gross_hops==230 and s.dead_decrease==130)
-- Same split rules as live; missing profile retains that share.
a,s=plan({1},{[1]=101,[2]=0,[4]=0},{[1]={{2},{3,4}}})
assert(a[1]==26 and a[2]==50 and a[4]==25 and s.final_living==75)
-- Cap, negative balance, and an estate without any heirs.
a,s=plan({1,4},{[1]=100,[2]=2147483646,[3]=-5,[4]=30},{[1]={{2},{3}}})
assert(a[1]==49 and a[2]==2147483647 and a[3]==45 and a[4]==nil)
assert(s.final_living==51)
print('Historical inheritance backfill tests passed.')
