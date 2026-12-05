# 0110 — Block bundling AllTheThings item-source data pending licence clearance

Status: blocked for B-322. [ADR 0105](0105-att-collection-observations.md)'s SavedVariables import is unchanged.

## Verified at the pin

The root [LICENSE](https://github.com/ATTWoWAddon/AllTheThings/blob/ee629c531431370afd0dc8b3d0b69dc4d0690f0c/LICENSE) of `ATTWoWAddon/AllTheThings@ee629c531431370afd0dc8b3d0b69dc4d0690f0c` is MIT. The [Era parser config](https://github.com/ATTWoWAddon/AllTheThings/blob/ee629c531431370afd0dc8b3d0b69dc4d0690f0c/.contrib/.db/standard/.config/classic/01%20-%20Classic%20Era.config) outputs to `db/Vanilla`; the [Forever config](https://github.com/ATTWoWAddon/AllTheThings/blob/ee629c531431370afd0dc8b3d0b69dc4d0690f0c/.contrib/.db/forever/.config/forever.config) outputs to `db/Camelot`. Both configs point at Wago inputs, and the upstream [download helper](https://github.com/ATTWoWAddon/AllTheThings/blob/ee629c531431370afd0dc8b3d0b69dc4d0690f0c/.contrib/.tools/.wago.update.bat#L41) fetches game-table CSVs from Wago Tools.

The Forever [world-drop source](https://github.com/ATTWoWAddon/AllTheThings/blob/ee629c531431370afd0dc8b3d0b69dc4d0690f0c/.contrib/.db/forever/world%20drops/world%20drops.lua#L4-L25) describes its recipe-boss lists as a union of Wowhead records. The [generated category](https://github.com/ATTWoWAddon/AllTheThings/blob/ee629c531431370afd0dc8b3d0b69dc4d0690f0c/db/Camelot/Categories/WorldDrops.lua#L236-L238) carries those lists as numeric item-to-creature links. Omitting names and prose would not remove those relationships from an extract.

## Decision

The root MIT grant does not establish redistribution rights for those third-party inputs. The pin does not provide a clear data-specific grant for the proposed item-source extract, and this review did not identify a separately cleared Era or Forever subset. Do not generate or ship an ATT data file, source names, lookup service or UI in this slice. This is a provenance gap, not a conclusion that all ATT data is restricted.

Reopen B-322 when redistribution of the exact fields and their upstream inputs is explicitly covered, or when a dataset or subset with documented permissive terms is identified. Verify the flavour and version separately from licensing; an Era extract is not evidence of current Forever availability.
