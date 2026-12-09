// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { QueryResultWithState } from '@cratis/arc/queries';
import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';
import type { CharacterObservedLockouts } from '../../../Agenda/Lockouts/Observing/Observing';
import type { AgendaTimer } from '../../../Agenda/Timers/Listing/Listing';
import { TimerKind } from '../../../Agenda/Timers/TimerKind';
import { TimerSource } from '../../../Agenda/Timers/TimerSource';
import { TimerStatus } from '../../../Agenda/Timers/TimerStatus';
import { formatDurability, lowestDurability, observedDurability } from '../../../Characters/Equipment/Audit/equipmentAudit';
import type { EquipmentAuditPreferences } from '../../../Characters/Equipment/Audit/equipmentPreferences';
import type { EquipmentSection } from '../../../Characters/Roster/Detail/Detail';
import { formatRelative, isStale } from '../../../Design/format';
import { assessEvidenceAge, evidenceAgeMarkers, type EvidenceAgeHours, type EvidenceSource } from '../../../Design/evidence';
import { isItemIdLabel, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import type { RestockCharacter, RestockLine } from '../../../Inventory/Restock/Shortfall/Shortfall';
import type { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { RaidPrepChecklist, RaidPrepItemReadiness } from '../Readiness/Readiness';
import type { groupRunPrepText } from './groupRunPrepText';

type Text = ReturnType<typeof groupRunPrepText.forLocale>;
export type PrepRead<T> = Pick<QueryResultWithState<T[]>, 'data' | 'isReady' | 'isPerforming' | 'hasData' | 'isAuthorized' | 'isSuccess'>;

export const readIssue = (result: Omit<PrepRead<unknown>, 'data'>, text: Text): string | undefined => {
    if (!result.isAuthorized) return text.refused;
    if (result.isPerforming && !result.hasData) return text.loading;
    if (!result.isSuccess) return text.failed;
    return undefined;
};

export const evidenceLines = <T>(result: PrepRead<T>, text: Text, empty: string, linesOf: (data: T[]) => string[]): string[] => {
    const issue = readIssue(result, text);
    if (issue) return [issue];
    const lines = linesOf(result.data);
    return lines.length ? lines : [empty];
};

export interface Presentation {
    now: Date;
    ageLimits?: EvidenceAgeHours;
    text: Text;
    format: ReturnType<typeof useMessageFormat>;
}

type Instant = Date | string | null | undefined;
type Snapshot = { observedAt?: Instant; completeness?: SectionCompleteness | null };

const joinEvidence = (...parts: (string | undefined | false)[]): string => parts.filter(Boolean).join(' · ');

export const snapshotAge = ({ observedAt, completeness }: Snapshot, { now, text, format, ageLimits }: Presentation,
    source: EvidenceSource = 'characterSection'): string => {
    const age = assessEvidenceAge(observedAt, source, ageLimits, now);
    return joinEvidence(
        observedAt ? formatRelative(observedAt, now, format.locale) : text.unknownAge,
        completeness === SectionCompleteness.partial && text.partial,
        age.stale && text.stale,
        ...evidenceAgeMarkers(age, format.locale),
    );
};

const itemLabel = (id: number, fallback: string, names: ItemNames, { text, format }: Presentation): string =>
    names.get(id)?.name ?? (isItemIdLabel(id, fallback) ? format.fill(text.itemId, { id }) : fallback);

type StockTarget = { itemId: number; itemName: string; target: number };

const stockLine = ({ itemId, itemName, target }: StockTarget, state: string, names: ItemNames, view: Presentation) =>
    view.format.fill(view.text.stockLine, { item: itemLabel(itemId, itemName, names, view), target, state });

const locationAge = (location: string, snapshot: Snapshot, view: Presentation): string =>
    `${labelOfLocation(location, view.text)}: ${snapshotAge(snapshot, view)}`;

const raidStockState = (item: RaidPrepItemReadiness, { now, text, format }: Presentation): string => {
    const hasAgedStock = item.holdings.some(({ quantity, observedAt }) => !!quantity && !!observedAt && isStale(observedAt, now));
    if (item.isReady && !hasAgedStock) return text.met;
    const short = item.missingQuantity ? format.fill(hasAgedStock ? text.shortLast : text.short, { quantity: item.missingQuantity }) : undefined;
    if (item.canCollectMail && !hasAgedStock) return joinEvidence(short, text.collectMail);
    return short ?? text.unknownStock;
};

export const checklistLines = (checklist: RaidPrepChecklist, names: ItemNames, view: Presentation): string[] => {
    const { text, format } = view;
    const heading = format.fill(checklist.assignment.raidPlanId ? text.planChecklist : text.generalChecklist, { name: checklist.assignment.templateName });
    return checklist.items.map(item => joinEvidence(
        heading,
        stockLine({ ...item, target: item.requiredQuantity }, raidStockState(item, view), names, view),
        ...item.holdings.map(holding => locationAge(holding.location, holding, view)),
    ));
};

// Group chat gets item IDs and readiness only, never template titles or player-supplied names.
export const shareableChecklistLines = (checklist: RaidPrepChecklist, view: Presentation): string[] => checklist.items.map(item =>
    view.format.fill(view.text.stockLine, { item: view.format.fill(view.text.itemId, { id: item.itemId }), target: item.requiredQuantity,
        state: raidStockState(item, view) }));

const labelOfLocation = (location: string, text: Text): string => {
    switch (location) {
        case 'bags': return text.bags;
        case 'bank': return text.bank;
        case 'mail': return text.mail;
        default: return location;
    }
};

const restockState = (line: RestockLine, stale: boolean, { text, format }: Presentation): string => {
    if (line.shortfall != null && line.shortfall > 0) {
        return format.fill(stale ? text.shortLast : text.short, { quantity: line.shortfall });
    }
    return !stale && line.state === 'met' ? text.met : text.unknownStock;
};

export const restockLines = (profile: RestockCharacter, names: ItemNames, view: Presentation): string[] => {
    const { bags, bank, savedAt } = profile;
    const { text, format, now } = view;
    const stale = profile.isStale || [bags, bank].some(section => section.observedAt && isStale(section.observedAt, now));
    return [
        joinEvidence(format.fill(text.savedAt, { age: formatRelative(savedAt, now, format.locale) }),
            locationAge('bags', bags, view), locationAge('bank', bank, view)),
        ...profile.lines.map(line => stockLine({ ...line, target: line.targetQuantity }, restockState(line, stale, view), names, view)),
    ];
};

const repairLines = (equipment: EquipmentSection, threshold: number, { text, format }: Presentation): string[] => {
    const durability = observedDurability(equipment.slots);
    const lowest = lowestDurability(durability);
    if (lowest === undefined) return [text.noDurability];
    const observation = format.fill(text.durability, { percent: formatDurability(lowest, format.locale) });
    const count = durability.filter(slot => slot.percent < threshold).length;
    return count ? [observation, format.fill(text.repair, { count, threshold: formatDurability(threshold, format.locale) })] : [observation];
};

export const gearLines = (equipment: EquipmentSection | undefined, preferences: EquipmentAuditPreferences, view: Presentation): string[] => {
    const { text, format } = view;
    if (!equipment || equipment.completeness === SectionCompleteness.unknown) return [joinEvidence(text.unknown, text.unknownAge)];
    const enchants = equipment.slots.filter(slot => slot.enchantId === 0 && preferences.enchantSlots.includes(slot.slot)).map(slot => slot.slot);
    const slots = (values: readonly number[]) => values.map(value => format.number(value)).join(', ');
    return [
        snapshotAge(equipment, view),
        ...repairLines(equipment, preferences.repairThreshold, view),
        ...(enchants.length ? [format.fill(text.missingEnchants, { slots: slots(enchants) })] : []),
        ...(equipment.emptySlots?.length ? [format.fill(text.emptySlots, { slots: slots(equipment.emptySlots) })] : []),
    ];
};

export const instanceKey = (name: string): string => name.trim().toUpperCase();

const isManualLockout = (timer: AgendaTimer): boolean => timer.source === TimerSource.manual && !timer.supersededByObserved &&
    (timer.kind === TimerKind.raidLockout || timer.kind === TimerKind.dungeonLockout);

export const instanceOptions = (lockouts: CharacterObservedLockouts | undefined, timers: AgendaTimer[]): string[] => {
    const names = [...timers.filter(isManualLockout).map(timer => timer.label), ...(lockouts?.instances ?? []).map(instance => instance.name)];
    return [...new Map(names.map(name => [instanceKey(name), name.trim()])).values()].filter(Boolean).sort();
};

const resetLabel = (at: Instant, { now, text, format }: Presentation): string => !at ? text.resetUnknown
    : format.fill(new Date(at) <= now ? text.resetPassed : text.resetAt, { when: format.dateTime(at) });

export const observedLockoutLines = (name: string, lockouts: CharacterObservedLockouts | undefined, view: Presentation, shareable = false): string[] =>
    lockouts?.instances.filter(instance => instanceKey(instance.name) === instanceKey(name)).map(instance => joinEvidence(
        shareable ? undefined : instance.name,
        (!shareable ? instance.difficulty : undefined) ?? (instance.difficultyId != null ? view.format.fill(view.text.difficultyId, { id: instance.difficultyId }) : undefined),
        instance.locked || instance.extended ? view.text.locked : view.text.notLocked,
        resetLabel(instance.resetsAt, view), snapshotAge(lockouts, view), lockouts.completeness === SectionCompleteness.partial && view.text.partialLockoutAge,
    )) ?? [];

export const manualLockoutLines = (name: string, timers: AgendaTimer[], view: Presentation, shareable = false): string[] =>
    timers.filter(timer => isManualLockout(timer) && instanceKey(timer.label) === instanceKey(name)).map(timer =>
        joinEvidence(shareable ? undefined : timer.label, view.text.manualLockout, resetLabel(timer.readyAt, view), snapshotAge({ observedAt: timer.recordedAt }, view, 'recordedTimer')));

const cooldownState = (timer: AgendaTimer, { now, text, format }: Presentation): string => {
    if (!timer.recordedAt || isStale(timer.recordedAt, now)) return text.unknown;
    if (timer.heldBySharedGroup) return text.sharedCooldown;
    switch (timer.status) {
        case TimerStatus.ready: return text.ready;
        case TimerStatus.inferredReady: return text.inferred;
        case TimerStatus.notReady: return format.fill(text.waiting, { when: timer.effectiveReadyAt ? format.dateTime(timer.effectiveReadyAt) : text.unknown });
        case TimerStatus.stale: return text.stale;
        default: return text.unknown;
    }
};

export const cooldownLines = (timers: AgendaTimer[], view: Presentation, shareable = false): string[] => timers
    .filter(timer => timer.kind === TimerKind.professionCooldown)
    .map(timer => joinEvidence(shareable ? undefined : timer.label, cooldownState(timer, view), timer.source === TimerSource.manual && view.text.manual,
        snapshotAge({ observedAt: timer.recordedAt }, view, 'recordedTimer')));
