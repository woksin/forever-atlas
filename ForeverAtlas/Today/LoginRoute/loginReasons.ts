// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { mailExpiryWindowMs } from '../../Agenda/agendaItems';
import type { AgendaItem } from '../../Agenda/agendaItems';
import { TimerKind } from '../../Agenda/Timers/TimerKind';
import { agendaChecklistRow, bagChecklistRows, todayChecklistRows } from '../../Characters/LoginChecklist/loginChecklistRows';
import type { LoginChecklistText } from '../../Characters/LoginChecklist/loginChecklistText';
import type { CharacterStorageCapacity } from '../../Inventory/Storage/Capacity/Capacity';
import type { useMessageFormat } from '../../Localization/useMessageFormat';
import { AuctionComparison } from '../../Market/Auctions/Monitoring/AuctionComparison';
import type { OwnAuction } from '../../Market/Auctions/Monitoring/Monitoring';
import { comparisonAt } from '../../Market/Auctions/Monitoring/relistPrice';
import type { RelistEntry } from '../../Market/Auctions/RelistWorklist/RelistWorklist';
import { freshForMs } from '../../Market/marketFormat';
import type { Activity } from '../Advice/Current/adviceTypes';
import { LoginPriority } from './LoginPriority';
import type { LoginReason } from './LoginReason';
import type { LoginRouteText } from './loginRouteText';

type Format = ReturnType<typeof useMessageFormat>;
type ChecklistPresentation = { now: Date; text: LoginChecklistText; format: Format };
type RoutePresentation = { now: Date; text: LoginRouteText; format: Format };

const isWithinWindow = ({ type, at }: AgendaItem, now: Date): boolean => {
    if (type === 'mail') return at !== undefined && at.getTime() - now.getTime() <= mailExpiryWindowMs;
    if (type === 'timer') return at !== undefined && at <= now;
    return true; // The checklist itself already excludes reminders that are not due.
};

const agendaPriority = ({ type, at, evidenceAt }: AgendaItem, stale: boolean, now: Date): LoginPriority => {
    if (stale) return LoginPriority.Verify;
    if (type === 'mail') return at && at > now ? LoginPriority.Expiring : LoginPriority.Verify;
    if (type === 'timer' && !evidenceAt) return LoginPriority.Verify;
    return type === 'repair' ? LoginPriority.Upkeep : LoginPriority.Due;
};

const isLockout = (kind?: TimerKind) => kind === TimerKind.raidLockout || kind === TimerKind.dungeonLockout;

export const agendaReasons = (items: readonly AgendaItem[], checklist: ChecklistPresentation, text: LoginRouteText): LoginReason[] =>
    items.flatMap(item => {
        const { characterId, type, at, evidenceAt, timer } = item;
        if (!characterId || !isWithinWindow(item, checklist.now)) return [];
        const row = agendaChecklistRow(item, checklist);
        if (!row) return [];
        const stale = !!row.stale && type !== 'reminder'; // A user-set reminder doesn't lose its due date with age.
        const priority = agendaPriority(item, stale, checklist.now);
        const label = at && isLockout(timer?.kind) && priority === LoginPriority.Due
            ? checklist.format.fill(text.reset, { label: item.title, time: checklist.format.instant(at) })
            : row.title;
        return [{ key: row.key, characterId, label, to: row.to, priority, stale, evidenceAt, deadline: at }];
    });

export const bagReasons = (capacities: readonly CharacterStorageCapacity[], checklist: ChecklistPresentation): LoginReason[] =>
    // Missing capacity doesn't, by itself, justify logging in.
    capacities.flatMap(({ id, bags }) => bagChecklistRows(bags ?? undefined, checklist, { includeUnknown: false }).map(row => ({
        key: row.key, characterId: id.toString(), label: row.title, to: row.to, stale: row.stale, evidenceAt: row.evidenceAt,
        priority: row.stale || !row.evidenceAt ? LoginPriority.Verify : LoginPriority.Upkeep,
    })));

const isRecent = (observedAt: Date, now: Date) => {
    const age = now.getTime() - observedAt.getTime();
    return age >= 0 && age <= freshForMs;
};

const auctionReason = (auction: OwnAuction, { now, text, format }: RoutePresentation): LoginReason | undefined => {
    const { listing } = auction;
    if (!listing.observedAt || listing.isDemo || !isRecent(listing.observedAt, now)) return;
    const { observedAt: evidenceAt, expiresAt } = listing;
    if (expiresAt && expiresAt <= now) return; // The owned-auctions query also excludes expired rows.
    const base = { key: 'auctions', characterId: listing.characterId.toString(), to: '/market?tab=my-auctions', evidenceAt };
    if (expiresAt && expiresAt.getTime() - now.getTime() <= freshForMs) return {
        ...base, priority: LoginPriority.Expiring, deadline: expiresAt,
        label: format.fill(text.expiringAuctions, { time: format.instant(expiresAt) }),
    };
    if (comparisonAt(auction, now.getTime()) !== AuctionComparison.undercut) return;
    return { ...base, priority: LoginPriority.Due, deadline: expiresAt ?? undefined, label: text.undercutAuctions };
};

const compareAuctions = (left: LoginReason, right: LoginReason): number => left.priority - right.priority ||
    (left.deadline?.getTime() ?? Number.MAX_SAFE_INTEGER) - (right.deadline?.getTime() ?? Number.MAX_SAFE_INTEGER);

/** Choose one auction reason per alt. Never infer a known expiry from a missing time or rank a stale ask. */
export const auctionReasons = (auctions: readonly OwnAuction[], presentation: RoutePresentation): LoginReason[] => {
    const best = new Map<string, LoginReason>();
    for (const auction of auctions) {
        const reason = auctionReason(auction, presentation);
        if (!reason) continue;
        const previous = best.get(reason.characterId);
        if (!previous || compareAuctions(reason, previous) < 0) best.set(reason.characterId, reason);
    }
    return [...best.values()];
};

type PassedAuction = { characterId: string; end: Date; evidenceAt?: Date; stale: boolean };

const passedAuction = ({ listing, reason, listingIsRecent }: RelistEntry, now: Date): PassedAuction | undefined => {
    if (reason !== 'scheduledEndPassed' || listing.isDemo) return;
    const { expiresAt: end, observedAt, characterId } = listing;
    if (!end || end > now) return;
    const evidenceAt = observedAt ?? undefined;
    const recent = evidenceAt ? isRecent(evidenceAt, now) : false;
    return { characterId: characterId.toString(), end, evidenceAt, stale: !listingIsRecent || !recent };
};

const comparePassed = (left: PassedAuction, right: PassedAuction) =>
    Number(left.stale) - Number(right.stale) || right.end.getTime() - left.end.getTime();

/** One check per character, kept separate from active auctions. A scheduled end is not a sale or return. */
export const passedAuctionReasons = (rows: readonly RelistEntry[] | undefined, { now, text, format }: RoutePresentation): LoginReason[] => {
    const latest = new Map<string, PassedAuction>();
    for (const row of rows ?? []) {
        const candidate = passedAuction(row, now);
        if (!candidate) continue;
        const previous = latest.get(candidate.characterId);
        if (!previous || comparePassed(candidate, previous) < 0) latest.set(candidate.characterId, candidate);
    }
    return [...latest.values()].map(({ characterId, end, evidenceAt, stale }) => ({
        key: 'passed-auctions', characterId, to: '/market?tab=my-auctions', evidenceAt, stale, someUndated: !evidenceAt,
        label: format.fill(text.passedAuctions, { time: format.instant(end) }),
        priority: stale ? LoginPriority.Verify : LoginPriority.Due,
    }));
};

const agendaActivityKinds = new Set(['cooldown', 'timer', 'reminder']);

export const adviceReasons = (activities: readonly Activity[], checklist: ChecklistPresentation, label: (activity: Activity, stale: boolean) => string): LoginReason[] => {
    const byCharacter = new Map<string, Activity[]>();
    for (const activity of activities) {
        const id = activity.characterId?.toString();
        if (!id || agendaActivityKinds.has(activity.kind)) continue;
        const group = byCharacter.get(id);
        if (group) group.push(activity);
        else byCharacter.set(id, [activity]);
    }
    return [...byCharacter].flatMap(([characterId, group]) => todayChecklistRows(group, characterId, checklist.now, label).flatMap(row => {
        const activity = group.find(candidate => `pick:${candidate.key}` === row.key);
        if (!activity) return [];
        return [{
            key: row.key, characterId, label: row.title, to: row.to, stale: row.stale,
            usesFixture: row.usesFixture, someUndated: row.someUndated, evidenceAt: row.evidenceAt, adviceRank: activity.rank,
            adviceMinutes: activity.minutes, priority: row.stale || activity.eligibility !== 'eligible' ? LoginPriority.Verify : LoginPriority.TodayPick,
        }];
    }));
};
