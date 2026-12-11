# Wealth and account balances

Run the updated `scripts/export-creature-stats.lua` in DFHack with the same loaded world as the Legends XML. Use the exact matching `-creature-stats.json` filename, then reload the Legends XML in LegendsViewer.

The optional sidecar arrays are `personal_accounts` (historical figure ID and signed balance) and `entity_accounts` (entity ID and signed balance). Old sidecars still load. Missing fields are not zero; signed balances and recorded zero are retained. The source is DFHack's `historical_figure.info.skills.account_balance` (abstract individual wealth) and `historical_entity.account` (documented worldgen-only, unsaved). See https://github.com/DFHack/df-structures/blob/master/df.history_figure.xml and https://github.com/DFHack/df-structures/blob/master/df.entity.xml.

The World Records Wealth & Accounts tab ranks positive balances, including living individuals, patrilineal dynasties (sum of known signed living member balances, with coverage), civilizations and other entities. Entity records are experimental; after save reload they may be zero or unrepresentative. These are export-time observations, not historical event values, physical assets, or total economic production. No new world is required for personal accounts where the field exists. No executable patch or save modification is performed.
