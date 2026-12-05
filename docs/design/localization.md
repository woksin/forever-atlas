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

Only the shell, navigation, command palette, shared Design defaults, and the new language picker have catalogs. Start subsequent slices by migrating their authored UI text and direct formatting calls:

| Modules | Remaining work |
| --- | --- |
| Accounts, Addon, Onboarding, Settings, Workspaces, Diagnostics | Import and setup flows, workspace selector and badges, coverage and settings panels, diagnostics and compatibility explanations |
| Today, Agenda, Goals, Notifications, Recap | Recommendations, planning and timer labels, history, notification text, and module-owned number and date formatting |
| Characters, Inventory, Collections, Professions, Progression | Roster and detail views, holdings, catalog and progress copy, and completeness overrides |
| Economy, Ledger, Farming, Forecasting, Workshop | Prices and evidence, charts and filters, activities, reports, and direct formatting calls |
| Content, Guide, Advisor | Timeline and editorial copy, sourcing and guidance screens, and advisor interaction text |

Migrated on `track/localize-modules-2` (each with its own `<module>Text.ts` catalog, English base and Norwegian Bokmål): Agenda, Collections, Guide, Recap. Calendar (`.ics`) export text in Agenda stays English. Progression and Content are still pending.

Migrated on `track/localize-modules-4`: Farming (`Farming/farmingText.ts`, including the `useCommandRunner` default failure message and locale-aware money and instant display).

Content (`Content/contentText.ts`; the label maps in `labels.ts` and `Corrections/labels.ts` are now functions of the catalog, and Content timestamps stay UTC with a localized "Unknown").

Progression is migrating by sub-area, each with its own `<area>Text.ts` catalog and shared enum labels in `Progression/progressionText.ts`: Gear (`Gear/gearText.ts`; the Pawn tag parser takes the catalog's `pawn` messages), Leveling (`Leveling/levelingText.ts`), Reputation (`Reputation/reputationText.ts`), Raids (`Raids/raidsText.ts`), Quests (`Quests/questsText.ts`), Training (`Training/trainingText.ts`), Forever mechanics (`ForeverMechanics/foreverText.ts`), Hub (`Hub/hubText.ts`), Raid prep (`Progression/RaidPrep/raidPrepText.ts`); the Catalog sub-area has no UI. Progression is fully migrated.

Module progress on this track (catalog `<module>Text.ts`, English base and `nb`):

- Done: Economy, Workshop, Accounts (import and upload screens), Onboarding, Workspaces, Diagnostics, Notifications (`notificationCategoryLabel` stays English for Recap).
- Done: Ledger (`ledgerText.ts`, `useLedgerLabels.ts`; `LedgerPage.tsx` migrated, `labels.ts` removed; Recap and the character hub use the ledger and notification catalogs), Forecasting (`forecastingText.ts`, `useForecastLabels.ts`), Advisor UI text (`advisorText.ts`; provider prompts and MCP tool descriptions stay English).
- Done: Inventory (`inventoryText.ts`, `useInventoryLabels.ts`). Server-supplied text (refusals, notes, scope blockers, rule problems, source labels from C# read models and commands) is shown as the server sent it and is not translated client-side; only client-authored strings are in the catalog.
- Done: Settings (`settingsText.ts`: page, backups, accessibility, addon compatibility, data coverage; language picker keeps `displayText.ts`). The accessibility page note that the interface language is English only is kept verbatim although it is now outdated.
- Done on `track/localize-modules-7`: Professions (`professionsText.ts`, all screens), Workshop leftovers, Goals (`Goals/goalsText.ts`), Addon (`Addon/addonText.ts`; `downloadAddonExport` takes its locale from `setAddonExportLocale`, set by the export form), `formatDateTime` in `Design/DisplayPreferences` takes the active locale, and a sweep of earlier modules (Diagnostics bundle failure, Agenda week heading, Characters hub upgrades labels). World-buff names in Agenda and item/zone/NPC names stay as given.
- Done: Market (Deals was migrated separately in `dealText.ts`). Done: shell (`Market/marketText.ts`, `useMarketFormat.ts`: page, chips, selector, index and item pages; money, quantity, percent and instant formatting use the active locale), Watchlist (`watchlistText.ts`), Prices (`pricesText.ts`, `usePricesLabels.ts`), Portfolio (`portfolioText.ts`, `usePortfolioLabels.ts`; the CSV export stays English), Sources (`sourcesText.ts`, `useSourcesLabels.ts`; registry policy text from the server is shown as sent). Selling (`Selling/sellText.ts`, `useSellLabels.ts`; sell advice CSV headers stay English), Investment (`Investment/investmentText.ts`) and Auctions/Monitoring (`Auctions/Monitoring/auctionsText.ts`, `useAuctionLabels.ts`; relist TSV stays English; undercut notification text localized) are migrated. Item, realm and provider names are not translated.

Server messages, third-party control labels, and game-data localization are separate work.
