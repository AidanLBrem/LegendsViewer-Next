# Retroactive inheritance

Install both scripts/economy-inheritance.lua and scripts/economy-inheritance-backfill.lua in the DFHack script search path. Back up the save. Run before ever activating live inheritance in apply mode:

    economy-inheritance-backfill audit
    economy-inheritance-backfill apply
    economy-inheritance-backfill status
    economy-inheritance start apply

Audit calculates the full plan without changing accounts or setting the applied marker. Apply executes a single synchronous pass and records a world-specific one-time marker. Save normally afterwards. If you wish to test again, restore a pre-backfill save rather than deleting the marker. A live audit is fine; a previous live apply is rejected to avoid paying partially settled estates twice.

## Rules

Existing positive abstract balances of dead historical figures are replayed in death-date order. A spouse/child who was alive at the decedent's death can inherit even if dead today; their own later estate is then processed. Multiple spouses and children use exactly the live script's allocation function. No new funds, debt forgiveness, inheritance tax or entity accounts. Remaining amounts stay on the deceased when no qualifying heirs or skill profile exist, or the destination hits the signed 32-bit cap. Living negative balances may be reduced by inheritance. The intermediate account changes are virtual until the entire plan is validated.

We infer kinship from both directions of recorded parent/child links. For marriages we prefer surviving spouse link addition/removal events at the death date. If no relevant event exists, present/deceased-spouse links are fallback evidence; former-spouse links alone do not qualify. Heirs must be born by the death and alive strictly after it; ambiguous same-year dates do not qualify. Historical event culling and incomplete relationships make this a reconstruction, not a perfect probate ledger. Children who died before the ancestor do not represent their branch; that is consistent with the live surviving-child rule. We do not rewrite historical events or assume that estate money would have survived future historical spending.

The summary separates final net money reaching living accounts from gross multi-generation transfer hops (which count the same funds at each inheritance). Account decreases and increases reconcile exactly. Dead balances may remain where no eligible successor exists. Historical transfers are not annual income or GDP.

Pure mock tests: lua scripts/tests/economy-inheritance-backfill-test.lua. Live DFHack testing remains required, especially historical marriage event enum names, save/reload, and very large worlds.
