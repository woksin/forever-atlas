// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { mailExpiryWindowMs } from '../../Agenda/agendaItems';
import type { AgendaItem } from '../../Agenda/agendaItems';
import { TimerKind } from '../../Agenda/Timers/TimerKind';
import { isStale } from '../../Design/format';
import type { DatedStorageCapacity } from '../../Inventory/Storage/Capacity/Capacity';
import type { useMessageFormat } from '../../Localization/useMessageFormat';
import type { Activity } from '../../Today/Advice/Current/adviceTypes';
import type { LoginChecklistText } from './loginChecklistText';

const lowBagSlots = 5;
const topPicks = 3;

interface Presentation {
    now: Date;
    text: LoginChecklistText;
    format: ReturnType<typeof useMessageFormat>;
}

export interface ChecklistRow {
    key: string;
    title: string;
    page: 'agenda' | 'professions' | 'storage' | 'today';
    to: string;
    evidenceAt?: Date;
    stale?: boolean;
    someUndated?: boolean;
    usesFixture?: boolean;
}

const isOld = (date: Date | undefined, now: Date): boolean => date !== undefined && isStale(date, now);

const timerLabel = (cooldown: boolean, stale: boolean, inferred: boolean, text: LoginChecklistText): string => {
    if (stale) return cooldown ? text.checkCooldown : text.checkTimer;
    if (inferred) return cooldown ? text.inferredCooldown : text.inferredTimer;
    return cooldown ? text.cooldown : text.timer;
};

type AgendaRowBase = Omit<ChecklistRow, 'title'>;

const timerRow = (item: AgendaItem, row: AgendaRowBase, character: string, { text, format }: Presentation): ChecklistRow | undefined => {
    const { timer, state } = item;
    if (!timer || timer.heldBySharedGroup || timer.supersededByObserved) return;
    if (!row.stale && state !== 'ready' && state !== 'inferred') return;
    const label = timerLabel(timer.kind === TimerKind.professionCooldown, row.stale === true, state === 'inferred', text);
    const ready = { ...row, title: format.fill(label, { label: item.title }) };
    return timer.isProfessionRecord ? { ...ready, page: 'professions', to: `/professions?character=${character}` } : ready;
};

const mailRow = (at: Date | undefined, row: AgendaRowBase, { now, text, format }: Presentation): ChecklistRow | undefined => {
    if (!at || (!row.stale && at.getTime() - now.getTime() > mailExpiryWindowMs)) return;
    const label = row.stale || at <= now ? text.checkMail : text.mail;
    return { ...row, title: format.fill(label, { time: format.instant(at) }) };
};

const agendaRow = (item: AgendaItem, character: string, presentation: Presentation): ChecklistRow | undefined => {
    const { evidenceAt, state } = item;
    const { now, text, format } = presentation;
    const stale = state === 'stale' || isOld(evidenceAt, now);
    const row: AgendaRowBase = { key: item.key, evidenceAt, stale, page: 'agenda', to: `/agenda?character=${character}` };
    switch (item.type) {
        case 'mail': return mailRow(item.at, row, presentation);
        case 'repair': return { ...row, title: [stale ? text.checkRepair : item.title, item.repairQuoteLabel].filter(Boolean).join(' · ') };
        case 'reminder': return state === 'due' ? { ...row, title: format.fill(text.reminder, { label: item.title }) } : undefined;
        case 'timer': return timerRow(item, row, character, presentation);
        default: return;
    }
};

export const agendaChecklistRow = (item: AgendaItem, presentation: Presentation): ChecklistRow | undefined =>
    item.characterId ? agendaRow(item, encodeURIComponent(item.characterId), presentation) : undefined;

export const agendaChecklistRows = (items: AgendaItem[], characterId: string, presentation: Presentation): ChecklistRow[] => {
    const character = encodeURIComponent(characterId);
    return items.filter(item => item.characterId === characterId).flatMap(item => agendaRow(item, character, presentation) ?? []);
};

/** Only complete capacity evidence can establish free slots. Item stacks do not imply slots. */
const countBagSlots = (bags: DatedStorageCapacity | undefined) => {
    if (!bags?.slots.complete) return;
    let free = 0;
    let total = 0;
    for (const container of bags.slots.containers) {
        if (container.id < 0) continue; // Exclude the keyring.
        if (container.slots == null || container.freeSlots == null) return;
        total += container.slots;
        free += container.freeSlots;
    }
    return total > 0 && free >= 0 && free <= total ? { free, total } : undefined;
};

export const bagChecklistRows = (
    bags: DatedStorageCapacity | undefined, { now, text, format }: Presentation, { includeUnknown = true } = {},
): ChecklistRow[] => {
    const evidenceAt = bags?.observedAt ?? undefined;
    const stale = isOld(evidenceAt, now);
    const row = { key: 'bags', page: 'storage' as const, to: '/inventory/storage', evidenceAt, stale };
    const slots = countBagSlots(bags);
    if (!slots) return includeUnknown ? [{ ...row, title: text.unknownBags }] : [];
    const needsVerification = stale || !evidenceAt;
    if (!needsVerification && slots.free > lowBagSlots) return [];
    return [{ ...row, title: format.fill(needsVerification ? text.checkBags : text.bags, slots) }];
};

export const todayChecklistRows = (activities: readonly Activity[], characterId: string, now: Date, label: (activity: Activity, stale: boolean) => string): ChecklistRow[] =>
    activities.filter(activity => activity.characterId?.toString() === characterId && activity.eligibility !== 'blocked' && !activity.supersededByKey)
        .slice(0, topPicks).map(activity => {
            const dates = activity.evidence.flatMap(ref => ref.observedAt ? [new Date(ref.observedAt).getTime()] : []);
            const evidenceAt = dates.length ? new Date(Math.min(...dates)) : undefined;
            const stale = activity.hasStaleInputs || isOld(evidenceAt, now);
            return {
                key: `pick:${activity.key}`,
                title: label(activity, stale),
                page: 'today',
                to: `/today?${new URLSearchParams({ character: characterId, evidence: activity.key })}`,
                evidenceAt,
                stale,
                someUndated: dates.length > 0 && dates.length < activity.evidence.length,
                usesFixture: activity.evidence.some(ref => ref.isFixture),
            };
        });
