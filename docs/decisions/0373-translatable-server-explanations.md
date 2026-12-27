# ADR 0373: Server explanations carry a translation key

Status: Implemented for the upgrade comparison (B-638, #373). Extends [ADR 0124](0124-arc-web-localization.md).

## Context

ADR 0124 translates text the page owns. Sentences that C# read models build were shown in English whatever the language.

## Decision

- A translatable server sentence is an `EvidenceNote`: a stable `Key`, the complete English `Text` and the inserted `Values` in a fixed order. Numbers use the invariant format.
- The server does not translate. The page looks the key up in a typed Arc catalog and fills the values by position. An unknown key or a missing value shows `Text`.
- Consumers that need plain text use `Text`.
- Times and copper in `Values` are sent raw (ISO 8601, whole copper). The page names the kind of each position by key and formats the values before filling, in every language (`formatNoteValues`); `Text` stays the fallback. Used by best use on the item page; sell or keep reasons carry no times or money.
- The first use is the upgrade comparison on the gear page: blocking notes, not-recommended reasons, the not-modelled list and the fixture catalog notice. The response of that query changes shape. It is computed on read; no event, stored read model, loot profile file or addon contract changes.

## Consequences

The language switch updates the open page, because translation happens in the browser. A new or changed sentence needs a key and both catalog entries; a Node spec compares the backend keys with the catalog. A changed meaning needs a new key. Game data inside `Values`, such as class names, stays as the server sent it.
