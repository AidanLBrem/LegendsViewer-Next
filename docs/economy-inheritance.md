# DFHack world-wide inheritance (experimental)

This optional script implements a rule missing from our current understanding of native historical-figure accounts. It is independent of LegendsViewer, and never modifies the executable or native save format. Test on a copied save with matching DFHack (53.17-r1 for DF 53.17).

## Install and run

Copy scripts/economy-inheritance.lua into a DFHack script search path, such as dfhack-config/scripts/. With a loaded Fortress or Adventure world, run:

    economy-inheritance start audit
    economy-inheritance run
    economy-inheritance status

Audit observes newly recorded deaths and logs proposed distributions; it does not modify account balances. Advance in-game time to see off-site historical deaths. When ready to actually change accounts:

    economy-inheritance start apply

Changing mode starts a new observation baseline (audit-period estates are not automatically paid). The script excludes all deaths already known at activation. Stopping pauses processing; resuming the same mode catches up on eligible deaths since the last scan. To stop:

    economy-inheritance stop

To resume after a restart, run economy-inheritance resume. Alternatively, add that command to the specific save's onLoad.init (only after opting in); the module's world-loaded hook also schedules a saved enabled configuration when the script has been loaded as a module. Save the game after activation to persist the configuration. Remove the onLoad command and stop the script to disable it; this does not reverse payments already made.

## Policy

* Only positive abstract personal account balances of recorded dead historical figures are eligible. No physical possessions, debts, taxes, entity accounts or money creation.
* With surviving spouses and children, spouses collectively receive floor(estate/2), children the rest. One class alone receives all. Multiple spouses/children split equally, with integer remainder in ascending figure-ID order.
* Only current spouse and child links on the deceased record count, and heirs must be alive at processing time. Missing profiles, no heirs, or int32 overflow leave the relevant share on the estate. The script does not allocate native skill profiles, pay a substitute heir, or process that estate again automatically.
* The deceased account is debited exactly the amount credited. Death keys (figure ID and death date) prevent repeat settlement. Recorded zero balances and no-heir estates are finalized; a later balance change is not retried.
* Every game day, the new historical event tail is checked for death events. Every seven days (or on run), all historical figures are reconciled against death records. This catches off-site historical figures and culled/missing events without scanning every figure every day. Anonymous unrecorded deaths cannot be handled. A late-recorded death dated before activation year is excluded. Simultaneous or delayed deaths are evaluated against heirs alive when processing occurs, not historical probate at the instant of death.
* World-specific progress, totals and the most recent 100 estate records use dfhack.persistent.saveWorldData; DFHack writes it alongside the normal game save. No separate external ledger is required. Normal save/restore should keep both balances and progress together; crash/interrupted save and interactions with other mods remain untested. Audit mode stores only observation state, not balance changes.
* No assumption that native DF never transfers wealth is made: the script reads the remaining positive balance. If DF has already reduced an estate, only what remains is eligible.

## Verify in LegendsViewer

Install the updated export-creature-stats.lua and rerun it with the exact Legends export prefix followed by -creature-stats.json, then reload that Legends export in the viewer. Open World Records → Inheritance. The exporter reads the existing world marker; do not repeat the backfill. Missing export, not applied, applied with zero transfers, and applied with transfers are distinct. The backfill card reports net living receipts, transfer hops, account changes, and conservation; older markers have no individual historical entries. New backfills retain a sample of the 100 largest net gains and 100 largest net decreases, not a complete transfer ledger. The live section shows the current mode's totals and up to 100 recent estate records. An enabled saved configuration does not prove that a timer is currently running. Audit figures are proposals, not money transferred.

## Sources and validation

DFHack 53.17-r1 Lua API (world persistent data, state hooks, timeout): https://docs.dfhack.org/en/stable/docs/dev/Lua%20API.html
Native types: https://github.com/DFHack/df-structures/blob/master/df.history_figure.xml and https://github.com/DFHack/df-structures/blob/master/df.history_event.xml

Live tests needed: off-site and on-site death, save/reload, no heirs, several heirs, missing skill profiles, integer cap, and no double payment. Pure split logic has a standalone mock test.

For retroactive redistribution of old estates, run [historical inheritance backfill](economy-inheritance-backfill.md) before first activating apply mode.
