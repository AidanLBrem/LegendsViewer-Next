# Economic analysis

Use the updated creature stats sidecar exporter, matching the Legends XML prefix. Existing sidecars remain readable.

* GDP proxy = sum of signed abstract account balances of living historical figures affiliated with a civilization; GDP/C proxy = that sum divided by the number of those figures with recorded accounts (zero balances included). Unknown balances are excluded, and coverage is displayed. These are stocks, not gross domestic product or annual income. No entity accounts or non-historical populations are included.
* Native `historical_figure.civ_id` is exported with accounts; older sidecars use unambiguous current membership only. Each figure is assigned to at most one civilization.
* Native `history_event_tradest.account_shift` and `history_event_gamblest.account_after - account_before` are recorded signed changes, including site and trade entity identifiers. Historical events may be culled. These are observed lifetime gains/losses, not all income, and can predate current affiliation.
* Successful/recruitment-context intrigue records (bribery, embezzlement, blackmail) and funding network source roles are evidence of funding connections, not quantified proceeds. No unobserved account balance is labeled legitimate or illicit. A future instrumented runtime ledger would be needed for complete provenance.

Executable 53.17 observations: `0x1405F0B61` adds 100 to the skill-profile account (economic context not conclusively labeled); `0x14061E402` adds a calculated amount and `0x14061E416` subtracts it from a second figure if present; `0x1406207A5–0x1406207A9` transfers a portion from an individual to an entity. These are not sufficient to reconstruct historical transaction amounts from current balances. Native structure reference: https://github.com/DFHack/df-structures/blob/master/df.history_event.xml
