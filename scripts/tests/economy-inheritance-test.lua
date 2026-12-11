-- Run from repository root: lua scripts/tests/economy-inheritance-test.lua
dfhack_flags = {module=true}
dfhack = {onStateChange={}}
dofile('scripts/economy-inheritance.lua')
local function check(amount, spouses, children, expected)
    local rows = split_estate(amount, spouses, children)
    local sum = 0
    assert(#rows == #expected)
    for i, row in ipairs(rows) do
        assert(row.id == expected[i][1] and row.amount == expected[i][2])
        sum = sum + row.amount
    end
    assert(sum <= amount)
    if #expected > 0 then assert(sum == amount) end
end
check(101, {1}, {2,3}, {{1,50},{2,26},{3,25}})
check(101, {1,2}, {}, {{1,51},{2,50}})
check(5, {}, {2,3,4}, {{2,2},{3,2},{4,1}})
check(10, {}, {}, {})
check(1, {1}, {2}, {{1,0},{2,1}})
check(2147483647, {1}, {2}, {{1,1073741823},{2,1073741824}})
print('Inheritance allocation tests passed.')
