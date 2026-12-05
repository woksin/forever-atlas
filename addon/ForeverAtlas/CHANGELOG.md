# Forever Atlas addon changelog

## Unreleased

- Added the current character's completed quest IDs to the `quests` section where the client exposes completion history, capped at 20,000 IDs. The section stays partial.
- Added the `attunements` section, with rows only for positive quest evidence: a completion flag read as true, or a listed quest in the visible log. The packaged quest IDs are candidates and unverified in the Forever client.
- Added the `questHistory` and `questFlags` capability flags. The quest collection setting covers all three observations.

## 0.2.0

- Added the draggable command center, character and inventory views, professions, timers, manual farm journal, shopping guide and settings.
- Added opt-out observation categories and feature-detected own mailbox, currencies, recipe and cooldown, reputation, quest, talent, lockout and auction observations. Preserved the core SavedVariables v1 import contract.
- Added independently configurable item tooltip lines, deferring overlaps to compatible loaded inventory and auction addons.
- Added scoped, expiring, offline companion data with an empty packaged fallback. Added release metadata; client compatibility and publication are pending.

## 0.1.0

- Added observation of character identity, bags, bank, equipment, professions, and money where supported by the client.
- Added `/fatlas status` and `/fatlas export` for the schema v1 SavedVariables handoff.
