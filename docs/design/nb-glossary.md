# Norsk bokmål glossary (`nb`)

> **Status: needs native speaker review.** Choices below were made by an editor who is not a native speaker, by majority use in the existing catalogs and by what Norwegian WoW players commonly say. Nothing here is verified with players.

Applies to every `nb` pack in `ForeverAtlas/**/*Text.ts`. English strings and keys never change. Use Bokmål (not Nynorsk), sentence case, and write compounds together (`yrkescooldown`, `lootlogg`). Use a hyphen only with proper names and abbreviations (`Atlas-addonen`, `SavedVariables-filen`, `ID-er`) or when a hyphen is needed for readability. Keep `{placeholder}` names and counts identical to the English string.

## Stays English

Proper nouns, product and addon names (Forever Atlas, Connector, Auctionator, BagSync, Questie …), Blizzard UI names (Interface, AddOns, SavedVariables, WTF, Well Rested), file names, CLI commands and flags, item, zone, NPC and realm names, world-buff names, and server-supplied text.

## Terms

| English | Norsk | Rationale |
| --- | --- | --- |
| workspace | arbeidsområde | Established in Layout and all modules. |
| character | karakter | What Norwegian players say; replaces mixed `figur`/`karakter`. Layout nav is now "Karakterer". |
| alt | alt (as in "Alts Forever") | Only appears in a product name; otherwise write "karakter". |
| account | konto | Plain Norwegian. |
| addon | addon (the addon: addonen; pl. addons) | Players say "addon"; English pack uses "Addon". Replaces `tillegg`. |
| Connector | Connector | Product name; no article ("med Connector"). |
| import / export | import / eksport (verbs: importere, eksportere) | Common loanwords, already consistent. |
| observed / unknown | observert / ukjent | Core product vocabulary. Unknown is never "tom" or "0". |
| stale | utdatert | Replaces `foreldet`. |
| snapshot | øyeblikksbilde | Already consistent. |
| demo / sample / test data / fixture | demo / eksempeldata / testdata | Three English terms stay three Norwegian ones; "fixture" is shown as "testdata". |
| auction house | auksjonshus (auksjonshuset) | Already consistent. |
| auction / listing | auksjon / oppføring | |
| undercut | underbud | Short and clear. |
| bags | vesker (veskene) | Majority; replaces `sekker`. |
| bank | bank (banken, banker) | |
| inventory | beholdning | Layout nav label. |
| item | gjenstand (market contexts: vare) | Inventory and characters use "gjenstand"; price screens use "vare" for goods. |
| stack | stabel | |
| mail | post (postkasse) | |
| reagent | reagens (pl. reagenser) | |
| recipe | oppskrift | |
| profession | yrke (pl. yrker) | Layout nav "Yrker"; replaces `profesjon`. |
| skill | ferdighet | |
| cooldown | cooldown (cooldownen, cooldowns) | Players use the English word; replaces `nedkjøling`. |
| lockout | lockout (lockouten, lockouts) | Same; replaces `utestenging`. |
| reset | reset (regional reset) | Game term; `tilbakestilling` is used only for undoing app settings. |
| reputation | omdømme | Layout nav; replaces `rykte`. |
| quest | oppdrag (oppdragslogg, oppdragsfremdrift) | Layout nav and Settings use "oppdrag"; replaces `quest`. |
| raid / dungeon | raid / dungeon | Players keep these. |
| loot / drop | loot / drop (lootlogg, dropforsøk) | Players keep these. |
| farming | farming; session: farmeøkt | Layout nav is now "Farming" (was `Ressursinnsamling`). |
| vendor | forhandler | Layout and Ledger wording; replaces `selger`/`leverandør` for NPC vendors. |
| provider | leverandør | Only for data and AI providers. |
| source | kilde | |
| reserve / keep / restock | reserve, reservasjon / behold / påfyll (påfyllsmål) | Short, parallel forms. |
| watchlist / watch | overvåkingsliste / overvåke | One spelling (`overvåking`, not `overvåkning`). |
| alert / notification | varsel | |
| forecast | prognose | |
| backtest | tilbaketest | Finance term, no game usage. |
| gold / silver / copper | gull / sølv / kobber | The denominations `g`, `s`, `c` stay. |
| disenchant | disenchant | Players use the English word; Layout nav text follows. |
| mount | mount | Players use the English word; "riddyr" is not used. |
| advisor | KI-rådgiver (rådgiveren) | Layout nav; `KI` for AI. |
| shopping list | handleliste | |
| session | økt (økten) | Bokmål definite singular `økten`, not `økta`. |
| goal / sub-goal / deadline | mål / delmål / frist | Goal tree. `gullmål`, `samlingsmål` as compounds. A goal "waits on" another: `venter på`. |

## Most debatable

`karakter` (vs `figur`), `addon` (vs `tillegg`), `cooldown`/`lockout` kept in English, `Farming` as a nav label, `gjenstand` vs `vare`, and `forhandler` for NPC vendors.
