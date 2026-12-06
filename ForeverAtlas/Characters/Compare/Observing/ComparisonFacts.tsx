// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, Typography } from '@mui/material';
import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';
import { TimerStatus } from '../../../Agenda/Timers/TimerStatus';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { formatDurability, lowestDurability, observedDurability } from '../../Equipment/Audit/equipmentAudit';
import type { EquipmentAuditPreferences } from '../../Equipment/Audit/equipmentPreferences';
import type { CharacterComparison, ComparisonSkills } from './Observing';
import { ObservationAge } from './ObservationAge';
import { characterComparisonText } from './characterComparisonText';

export const EvidenceList = ({ children }: { children: ReactNode }) => <Box component='ul' sx={{ my: 0, ps: 2.5, overflowWrap: 'anywhere' }}>{children}</Box>;

export const LevelEvidence = ({ character }: { character: CharacterComparison }) => {
    const text = useTranslation(characterComparisonText);
    const format = useMessageFormat();
    return <>{character.level == null ? text.unknown : format.number(character.level)}<ObservationAge observedAt={character.levelObservedAt} /></>;
};

export const GoldEvidence = ({ gold }: { gold: CharacterComparison['gold'] }) => {
    const text = useTranslation(characterComparisonText);
    const format = useMessageFormat();
    if (!gold) return text.unknown;
    const amount = gold.copper == null ? null : BigInt(gold.copper);
    return <>
        {amount == null ? text.unknown : `${(amount / 10000n).toLocaleString(format.locale)}g ${amount % 10000n / 100n}s ${amount % 100n}c`}
        {(gold.fromHistory || gold.source) && <Typography component='div' variant='caption' color='text.secondary'>
            {gold.fromHistory ? text.history : gold.source}
        </Typography>}
        <ObservationAge observedAt={gold.observedAt} completeness={gold.completeness} />
    </>;
};

export const SkillEvidence = ({ skills }: { skills?: ComparisonSkills | null }) => {
    const text = useTranslation(characterComparisonText);
    const format = useMessageFormat();
    if (!skills) return text.unknown;
    if (skills.completeness === SectionCompleteness.unknown) return <>{text.unknown}<ObservationAge observedAt={skills.observedAt} /></>;
    return <>
        {skills.lines.length ? <EvidenceList>
            {skills.lines.map(({ header, key, name, rank, cap }) => <li key={JSON.stringify([header, key, name])}>
                {format.fill(text.rank, { name: header ? `${name} (${header})` : name, rank, cap: cap ?? text.unknown })}
            </li>)}
        </EvidenceList> : skills.completeness === SectionCompleteness.complete ? text.none : text.unknown}
        <ObservationAge observedAt={skills.observedAt} completeness={skills.completeness} />
    </>;
};

export const ItemLevelEvidence = ({ equipment }: { equipment: CharacterComparison['equipment'] }) => {
    const text = useTranslation(characterComparisonText);
    const format = useMessageFormat();
    if (!equipment) return text.unknown;
    if (equipment.completeness === SectionCompleteness.unknown) return <>{text.unknown}<ObservationAge observedAt={equipment.observedAt} /></>;
    const levels = equipment.slots.flatMap(slot => slot.itemLevel != null && slot.itemLevel > 0 ? [slot.itemLevel] : []);
    return <>
        {levels.length ? format.fill(text.itemLevelCoverage, {
            level: format.number(levels.reduce((sum, level) => sum + level, 0) / levels.length, 1),
            known: levels.length, total: equipment.slots.length,
        }) : text.unknown}
        <ObservationAge observedAt={equipment.observedAt} completeness={equipment.completeness} />
    </>;
};

export const ReadinessEvidence = ({ equipment, policy }: { equipment: CharacterComparison['equipment']; policy?: EquipmentAuditPreferences }) => {
    const text = useTranslation(characterComparisonText);
    const format = useMessageFormat();
    if (!equipment) return text.unknown;
    if (equipment.completeness === SectionCompleteness.unknown) return <>{text.unknown}<ObservationAge observedAt={equipment.observedAt} /></>;
    const slotsLabel = (slots: number[]) => slots.map(slot => format.fill(text.slot, { slot })).join(', ');
    const durability = observedDurability(equipment.slots);
    const lowest = lowestDurability(durability);
    const expected = policy?.enchantSlots ?? [];
    const enchantSlots = equipment.slots.filter(slot => expected.includes(slot.slot));
    const missingEnchants = enchantSlots.filter(slot => slot.enchantId === 0).map(slot => slot.slot);
    const unknownEnchants = enchantSlots.filter(slot => slot.enchantId == null).map(slot => slot.slot);
    const low = policy ? durability.filter(slot => slot.percent < policy.repairThreshold).map(slot => slot.slot) : [];
    return <>
        <EvidenceList>
            <li>{format.fill(text.durability, { value: lowest == null ? text.unknown : formatDurability(lowest, format.locale) })}</li>
            {policy && <li>{format.fill(text.lowDurability, {
                threshold: policy.repairThreshold, value: low.length ? slotsLabel(low) : durability.length ? text.none : text.unknown,
            })}</li>}
            <li>{format.fill(text.emptySlots, { value: equipment.emptySlots == null ? text.unknown : slotsLabel(equipment.emptySlots) || text.none })}</li>
            <li>{policy && !expected.length ? text.noEnchantChecks : format.fill(text.missingEnchants, {
                value: missingEnchants.length ? slotsLabel(missingEnchants) : enchantSlots.length > unknownEnchants.length ? text.none : text.unknown,
            })}</li>
            {unknownEnchants.length > 0 && <li>{format.fill(text.unknownEnchants, { slots: slotsLabel(unknownEnchants) })}</li>
        </EvidenceList>
        <ObservationAge observedAt={equipment.observedAt} completeness={equipment.completeness} />
    </>;
};

export const CooldownEvidence = ({ cooldowns }: Pick<CharacterComparison, 'cooldowns'>) => {
    const text = useTranslation(characterComparisonText);
    const format = useMessageFormat();
    const labels: Record<TimerStatus, string> = {
        [TimerStatus.unknown]: text.unknown, [TimerStatus.notReady]: text.notReady, [TimerStatus.ready]: text.ready,
        [TimerStatus.inferredReady]: text.inferredReady, [TimerStatus.stale]: text.timerStale,
    };
    if (!cooldowns.length) return text.unknown;
    return <EvidenceList>{cooldowns.map(timer => <li key={timer.id.toString()}>
        {timer.label} · {labels[timer.status]} · {timer.isObserved ? text.observedTimer : text.manualTimer}
        {timer.readyAt && <Typography component='div' variant='caption'>{format.fill(text.readyAt, { time: format.instant(timer.readyAt) })}</Typography>}
        <ObservationAge observedAt={timer.recordedAt} manual={!timer.isObserved} source='recordedTimer' />
    </li>)}</EvidenceList>;
};

export const LockoutEvidence = ({ lockouts }: Pick<CharacterComparison, 'lockouts'>) => {
    const text = useTranslation(characterComparisonText);
    const format = useMessageFormat();
    if (!lockouts) return text.unknown;
    if (lockouts.completeness === SectionCompleteness.unknown) return <>{text.unknown}<ObservationAge observedAt={lockouts.observedAt} /></>;
    return <>
        {lockouts.instances.length ? <EvidenceList>{lockouts.instances.map((instance, index) => <li key={index}>
            {[instance.name, instance.difficulty, instance.locked ? text.saved : text.notSaved, instance.extended && text.extended].filter(Boolean).join(' · ')}
            {instance.resetsAt && <Typography component='div' variant='caption'>{format.fill(text.resets, { time: format.instant(instance.resetsAt) })}</Typography>}
        </li>)}</EvidenceList> : lockouts.completeness === SectionCompleteness.complete ? text.none : text.unknown}
        <ObservationAge observedAt={lockouts.observedAt} completeness={lockouts.completeness} />
    </>;
};
