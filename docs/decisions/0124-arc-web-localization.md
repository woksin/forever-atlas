# ADR 0124: Use Arc for web localization

**Status:** Accepted for B-215 (web infrastructure only).

## Context

The shell needs a predictable English default and an opt-in Bokmål translation without adding dependencies or sweeping strings across modules. The resolved `@cratis/arc` and `@cratis/arc.react` 25.16.2 packages expose a locale store, typed translation packs and React hooks. Cratis Components' message packs cover its own built-in controls, not application copy.

## Decision

- Use `defineTranslations` and `useTranslation` for complete module-owned catalogs. Resolve exact locale, parent language, then English using Arc. Do not introduce an application translation engine or external package.
- Give the existing Arc host a locale store. Persist the user's selection separately in browser storage, like theme mode, so System stays distinct from the explicit language it resolves to. English is the first-run choice, even on a Bokmål browser; System follows supported browser preferences only when selected.
- Localize authored Layout and shared Design text plus the picker. Use `Intl` for presentation formatting without changing copper math, existing English wording, or calendar and observation semantics.
- Leave the server, addon Lua tables, and application-wide Components provider configuration unchanged. Arc propagates the locale on requests and reconnects live queries on a switch; the server is not configured to translate its messages in this slice.

## Consequences

Sections not migrated yet remain English. Module owners can add catalogs independently and keep domain tokens and server responses untouched. No database, addon export, or dependency migration is needed. See the [localization guide](../design/localization.md).
