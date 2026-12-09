// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';
import { characterRolesText } from '../../../Characters/Roster/Roles/characterRolesText';
import { roleOptions } from '../../../Characters/Roster/Roles/roleOptions';
import { assessEvidenceAge, evidenceAgeMarkers, type EvidenceSource } from '../../../Design/evidence';
import { useEvidenceAgeLimits } from '../../../Design/EvidenceAgeContext';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { useInstanceCapText } from '../../Instances/useInstanceCapText';
import { TimerStatus } from '../../Timers/TimerStatus';
import { useNow } from '../../useNow';
import { dungeonPartyText } from './dungeonPartyText';
import type { DungeonPartyCharacter, PartyTimer } from './Planning';
import { PartyLockoutState } from './PartyLockoutState';

const join = (...parts: (string | false | null | undefined)[]) => parts.filter(Boolean).join(' · ');

/** Shared wording for the visible evidence and the private plain-text plan. */
export const usePartyEvidence = () => {
    const text = useTranslation(dungeonPartyText);
    const roles = useTranslation(characterRolesText);
    const format = useMessageFormat();
    const cap = useInstanceCapText();
    const limits = useEvidenceAgeLimits();
    const now = useNow();
    const age = (at?: Date | null, source: EvidenceSource = 'characterSection', recorded = false) => {
        if (!at || !Number.isFinite(new Date(at).getTime())) return text.unknownAge;
        const assessment = assessEvidenceAge(at, source, limits, now);
        return join(format.fill(recorded ? text.recorded : text.observed, { age: formatRelative(at, now, format.locale) }),
            assessment.stale && text.stale, ...evidenceAgeMarkers(assessment, format.locale));
    };
    const timerLine = ({ label, recordedAt, status, readyAt, isObserved }: PartyTimer) => join(label, {
        [TimerStatus.unknown]: text.unknown,
        [TimerStatus.notReady]: readyAt ? format.fill(text.waiting, { when: format.instant(readyAt) }) : text.unknown,
        [TimerStatus.ready]: isObserved ? text.ready : text.inferred,
        [TimerStatus.inferredReady]: text.inferred,
        [TimerStatus.stale]: join(text.unknown, text.stale),
    }[status], age(recordedAt, 'recordedTimer', !isObserved));

    return (character: DungeonPartyCharacter, dungeon: string, min: number, max: number) => {
        const { level, levelObservedAt, lockouts, bags, repair, cooldowns, quests, hourlyBudgets } = character;
        const matches = (label: string) => dungeon !== '' && label.trim().toUpperCase() === dungeon.toUpperCase();
        const observedLocks = lockouts?.instances.filter(row => matches(row.name)) ?? [];
        const manualLocks = character.manualLockouts.filter(row => matches(row.label));
        const partialLockouts = lockouts?.completeness === SectionCompleteness.partial && text.partial;
        const noMatchingSave = dungeon && lockouts?.freshComplete && !assessEvidenceAge(lockouts.observedAt, 'unsavedLockout', limits, now).stale;
        const lockLines = observedLocks.map(row => join(row.difficulty, {
            [PartyLockoutState.unknown]: text.unknown, [PartyLockoutState.saved]: text.saved,
            [PartyLockoutState.unsaved]: text.unsaved, [PartyLockoutState.resetPassed]: text.resetPassed,
            [PartyLockoutState.reportedSave]: text.reportedSave,
        }[row.state], row.resetsAt && format.fill(text.resetsAt, { when: format.instant(row.resetsAt) }),
        age(row.observedAt, row.state === PartyLockoutState.unsaved ? 'unsavedLockout' : 'recordedTimer'), partialLockouts));
        if (!lockLines.length) lockLines.push(join(noMatchingSave ? text.noLockout : text.unknown,
            age(lockouts?.observedAt, 'unsavedLockout'), partialLockouts));

        return [
            { label: text.level, lines: [join(level == null ? text.unknown
                : format.fill(!min || !max ? text.levelWithoutRange : level >= min && level <= max ? text.fits : text.outside, { level }), age(levelObservedAt))] },
            { label: text.roles, lines: [roleOptions.filter(role => character.roles.includes(role.value)).map(role => roles[role.label]).join(', ') || text.noRoles] },
            { label: text.lockout, lines: [...lockLines, ...manualLocks.map(row => join(text.manual, timerLine(row)))] },
            { label: text.cap, lines: hourlyBudgets.length ? hourlyBudgets.map(row => join(cap.source(row.source),
                row.remaining == null ? cap.text.unknown : format.fill(text.budget, { remaining: row.remaining, cap: row.cap, entries: row.entries }),
                row.nextSlotAt && format.fill(text.nextSlot, { when: format.instant(row.nextSlotAt) }), age(row.observedAt))) : [text.unknown] },
            { label: text.repair, lines: [join(repair?.needed == null ? text.unknown : repair.needed ? text.repairNeeded : text.noRepair,
                repair && (repair.fromRepairer ? text.repairer : text.equipment), age(repair?.observedAt))] },
            { label: text.bags, lines: [join(bags?.freeSlots == null ? text.unknown : format.fill(text.free, { count: bags.freeSlots }), bags?.low && text.low, age(bags?.observedAt))] },
            { label: text.cooldowns, lines: cooldowns.length ? cooldowns.map(timerLine) : [text.unknown] },
            { label: text.quests, lines: [
                join(quests.sharedOpenQuests.length === 0 && (quests.completeness === SectionCompleteness.unknown ? text.unknown : text.noOverlap),
                    age(quests.observedAt), quests.completeness === SectionCompleteness.partial && text.partial),
                ...quests.sharedOpenQuests.map(quest => join(quest.name || format.fill(text.questId, { id: quest.id }),
                    ...quest.objectives.map(objective => join(objective.text, age(objective.observedAt))))),
            ] },
        ];
    };
};
