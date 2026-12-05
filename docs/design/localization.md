# Web localization

The web app starts in English. **Settings → Display → Language** lets users choose **System**, **English**, or **Norsk bokmål**. System is opt-in: it follows the first supported browser language and uses English if none match. The choice is browser-local (`forever-atlas.locale`), like theme mode, not tied to a workspace or an import. If storage is blocked, it lasts until the page is reloaded.

## Add a module catalog

Keep catalogs next to the module or slice that owns the text. Define a complete English base, then add a complete Bokmål pack with the same keys. Arc checks both packs' shape in TypeScript. Components can import their own catalog directly; there is no central key registry.

```tsx
import { defineTranslations } from '@cratis/arc/localization';
import { useTranslation } from '@cratis/arc.react';

const journalText = defineTranslations('en', {
    import: { title: 'Import history' },
}, {
    nb: { import: { title: 'Importhistorikk' } },
});

export const ImportHeading = () => {
    const text = useTranslation(journalText);
    return <h2>{text.import.title}</h2>;
};
```

- Name keys for their role, in lower camel case under a feature or surface (`search.noMatches`, `query.failure`). Keep the key stable when wording changes. Do not use English sentences as keys.
- Include accessibility labels, empty and failure states, and visible hints. Move the existing English wording verbatim. Use whole messages for sentences and named placeholders such as `{count}` so each language can place values naturally. Keep interpolated values as React text, not HTML.
- Translate application copy, not routes, enum tokens, game data, character names, workspace names or messages supplied by the server. Shared components localize their own defaults; override props still display the caller's text.
- For in-scope numbers and relative times, use the shared formatting helpers with the active locale (`useLocale()?.formatLocale` from `@cratis/arc.react`). Direct helper calls without a locale keep their English defaults. Preserve copper math and the `g`, `s`, `c` denominations; only presentation is localized. Do not apply `Intl` to stored timestamps, wire values or calendar exports.

## Fallback

Arc checks the exact locale, then the language (for example, `nb-NO` → `nb`), then the module's `en` base. A module without a Bokmål pack can pass `{}` as the third argument and still display its English base. With `defineTranslations`, a pack you do register must be complete; incomplete packs are caught at compile time. Register any future supported regional locale in `Localization/AtlasLocaleProvider.tsx` and keep its language pack as the parent fallback. Locale tags are BCP 47, such as `en`, `nb` and `nb-NO`, not addon client IDs.

## Addon locales

The in-game addon has a separate Lua table: `addon/ForeverAtlas/ForeverAtlas.toc` loads `Locales/enUS.lua` before the UI. It defines `ns.L`, the default English labels and `string.format` templates for the addon. The addon currently ships only `enUS` and does not switch tables based on the web preference. Any future addon pack should follow WoW client locale identifiers and fall back to `enUS`; it does not require a change to web catalogs or SavedVariables fields. Conversely, selecting Norsk bokmål in the web app does not change the game client or its addon.

## Migration status

Every web module under `ForeverAtlas/` now has its own English base and Norsk bokmål catalog (`*Text.ts`, checked by listing the files): Accounts, Addon, Advisor, Agenda, Characters, Collections, Content, Design, Diagnostics, Economy, Farming, Forecasting, Goals, Guide, Inventory, Layout (shell, navigation, command palette), Ledger, Market (Watchlist, Prices, Portfolio, Sources, Selling, Investment, Auctions/Monitoring, Deals), Notifications, Onboarding, Professions, Progression (one catalog per sub-area plus `progressionText.ts`), Recap, Settings, Today, Workshop and Workspaces. Money, quantity, percent and instant formatting in these modules use the active locale. New or changed UI text in any module should extend its existing catalog, not add hard-coded strings. Not built, run or reviewed by a Bokmål speaker; the wording is unverified.

What genuinely remains:

| Area | State |
| --- | --- |
| Server-supplied text | Refusals, notes, scope blockers, rule problems, registry policy text and source labels from C# read models and commands are shown as the server sent them (English). |
| Exports | CSV (Portfolio, Sell advice headers), TSV (auction relist) and ICS calendar files stay English by design. |
| Item labels | `ItemLabel` and the Workshop reagent label fall back to the English `Item #<id>` when no name was observed. |
| Game data | Item, zone, NPC, faction, realm, provider and world-buff names are shown as observed or authored; they are not translated. |
| Advisor internals | Provider prompts and MCP tool descriptions stay English. |
| Addon (Lua) | `Locales/enUS.lua` only; no other pack, and the web language choice does not affect it. |
| Stale copy | `settingsText.ts` `languageNote` still says the interface is English only; it predates the language picker and should be corrected. |

Third-party control labels and any translation of game data are separate work.
