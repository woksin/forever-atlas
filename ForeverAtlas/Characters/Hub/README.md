# Character hub

The per-character hub: `CharacterHubSections` composes compact sections, each rendered through `HubSection` (title, freshness tag, top rows, link to the page that owns the data).

- **State ownership.** Each section binds its own generated query and derives its rows inline; `freshness.ts` is the pure freshness decision (`none`/`stale`/`fresh`, mirroring the server's seven day rule). Sections own no shared state.
- **Extension point.** Add a section by rendering `HubSection` with `freshness`, `observedAt`, `howToImport` and optional `link`/`footer`, then add it to `CharacterHubSections`.
- **Styling.** `CharacterHub.css` holds the BEM classes (`hub-section`, `hub-rows`, `character-hub__sections`) on `--cratis-*` tokens; text sizes use the font-size tokens.
- **Open migration.** The section links (`HubSection`, `EquipmentAuditSection`, `UpgradesSection`) are still MUI `Button` + `RouterLink` (audit F1 hold).
