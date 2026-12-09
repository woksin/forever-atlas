// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ImportBatch } from '../Accounts/Import/History/History';
import { dateInZone } from '../Agenda/Week/weekItems';
import type { JourneyMoment } from '../Characters/Journey/JourneyMoment';
import { JourneyMomentKind } from '../Characters/Journey/JourneyMomentKind';
import { describeMoment } from '../Characters/Journey/Timeline/JourneyPanel';
import { CharacterCurrencyHistory } from '../Characters/Roster/Currencies/History/History';
import { CharacterDirectoryEntry } from '../Characters/Roster/Directory/Directory';
import { GoldGoalStatus } from '../Goals/Gold/GoldGoalStatus';
import { GoalKind } from '../Goals/Milestones/GoalKind';
import { GoalMilestone } from '../Goals/Milestones/Listing/Listing';
import { GoalState } from '../Goals/Tree/Overview/GoalState';
import { AuctionOutcomePeriod } from '../Market/Selling/Outcomes/Outcomes';
import { formatDuration, formatRate, formatSignedCopper } from '../Farming/money';
import { FarmSessionView } from '../Farming/Sessions/Journal/Journal';
import { CashDirection } from '../Ledger/CashDirection';
import { LedgerCategory } from '../Ledger/LedgerCategory';
import { SentMailLog } from '../Inventory/OutgoingMail/Sent/Sent';
import { InTransitMail } from '../Inventory/OutgoingMail/Transit/Transit';
import { LedgerPeriod } from '../Ledger/Statement/Period/Period';
import { FiredAlert } from '../Notifications/AlertHistory/Listing/Listing';
import { CharacterProfessionRecords } from '../Professions/Matrix/Records/Records';
import { CharacterPlayedTimeRow } from '../Progression/Leveling/PlayedTime/PlayedTime';
import { fillTemplate } from '../Localization/fillTemplate';
import { RecapPeriod } from './recapPeriod';
import { RecapText } from './recapText';

export interface RecapBlock {
    title: string;
    source: string;
    summary?: string;
    rows?: string[];
    note?: string;
    empty?: boolean;
    status?: 'loading' | 'unavailable';
}

export const readStatus = (read: { isReady: boolean; isSuccess: boolean; isAuthorized: boolean }): RecapBlock['status'] =>
    !read.isAuthorized || !read.isSuccess ? 'unavailable' : !read.isReady ? 'loading' : undefined;

/** Active-language catalog and number locale shared by every block builder. */
export interface RecapContext {
    text: RecapText;
    locale: string;
    /** Ledger category names in the active language, keyed by the ledger category. */
    ledgerCategories: Record<LedgerCategory, string>;
    /** Notification category names in the active language, keyed by the server's kind token. */
    notificationCategories: Record<string, string>;
}

type FormatAt = (date: Date) => string;
type InPeriod = (date: Date | null | undefined) => boolean;
type NameOf = (id: CharacterDirectoryEntry['id'] | null | undefined) => string;

const characterNoun = (text: RecapText, count: number) => count === 1 ? text.common.characterOne : text.common.characterMany;

const ledgerCategoriesForRecap = (totals: LedgerPeriod['byCategory']) => [
    ...totals.filter(item => item.category !== LedgerCategory.gdkp).slice(0, 5),
    ...totals.filter(item => item.category === LedgerCategory.gdkp),
];

export const withGdkpGoldContext = ({ text, locale }: RecapContext, gold: RecapBlock, ledger?: LedgerPeriod | null): RecapBlock => {
    const gdkp = ledger?.byCategory?.filter(total => total.category === LedgerCategory.gdkp) ?? [];
    if (!gdkp.length) return gold;
    const net = gdkp.reduce((sum, total) => sum + (total.direction === CashDirection.income ? total.copper : -total.copper), 0);
    const row = fillTemplate(text.gold.gdkp, { amount: formatSignedCopper(net, true, locale) });
    return { ...gold, empty: false, rows: [...(gold.rows ?? []), row] };
};

export const ledgerBlock = ({ text, locale, ledgerCategories }: RecapContext, ledger?: LedgerPeriod): RecapBlock => ({
    title: text.ledger.title,
    source: text.ledger.source,
    summary: ledger?.netCopper == null ? undefined : fillTemplate(text.ledger.net, { amount: formatSignedCopper(ledger.netCopper, true, locale) }),
    rows: ledgerCategoriesForRecap(ledger?.byCategory ?? []).map(item => {
        const income = item.direction === CashDirection.income;
        return fillTemplate(text.ledger.row, {
            category: ledgerCategories[item.category] ?? text.ledger.other,
            direction: income ? text.ledger.income : text.ledger.expense,
            amount: formatSignedCopper(income ? item.copper : -item.copper, true, locale),
        });
    }),
    note: ledger?.inputError ?? (ledger?.byCategory?.length ? text.ledger.note : undefined),
    empty: ledger?.netCopper == null && !ledger?.inputError,
});

export const farmBlock = ({ text, locale }: RecapContext, sessions: FarmSessionView[], inPeriod: InPeriod, formatAt: FormatAt, nameOf: NameOf): RecapBlock => {
    const ended = sessions.filter(session => !session.isSample && session.endedAt != null && inPeriod(session.endedAt));
    const timed = ended.filter(session => session.activeSeconds != null);
    const time = timed.length ? formatDuration(timed.reduce((sum, session) => sum + session.activeSeconds!, 0), text.common.unknown) : text.common.unknown;
    const missing = ended.length - timed.length;
    return {
        title: text.farm.title,
        source: text.farm.source,
        summary: ended.length ? `${fillTemplate(text.farm.summary, { count: ended.length, time })}${missing ? fillTemplate(text.farm.missingTime, { count: missing }) : ''}` : undefined,
        empty: ended.length === 0,
        rows: ended.sort((left, right) => +new Date(right.endedAt!) - +new Date(left.endedAt!)).map(session =>
            fillTemplate(text.farm.row, {
                at: formatAt(session.endedAt!),
                character: nameOf(session.characterId),
                route: session.routeName ?? text.farm.defaultRoute,
                active: formatDuration(session.activeSeconds, text.common.unknown),
                rate: formatRate(session.realizedCopperPerHour, text.common.unknown, locale),
            })),
    };
};

export interface NamedMoment {
    name: string;
    moment: JourneyMoment;
}

export const journeyBlocks = ({ text }: RecapContext, moments: NamedMoment[], formatAt: FormatAt): RecapBlock[] => {
    const questKind = JourneyMomentKind.questTurnedIn;
    const sorted = [...moments].sort((left, right) => +new Date(right.moment.occurredAt) - +new Date(left.moment.occurredAt));
    const journey = sorted.filter(({ moment }) => moment.kind !== questKind);
    const quests = sorted.filter(({ moment }) => moment.kind === questKind);
    const describe = ({ name, moment }: NamedMoment) => `${formatAt(moment.occurredAt)} · ${name} · ${describeMoment(moment)}`;
    return [
        {
            title: text.journey.title,
            source: text.journey.source,
            rows: journey.map(describe),
            empty: journey.length === 0,
        },
        {
            title: text.journey.questTitle,
            source: text.journey.questSource,
            summary: quests.length ? fillTemplate(text.journey.questSummary, { count: quests.length }) : undefined,
            rows: quests.map(describe),
            empty: quests.length === 0,
            note: text.journey.questNote,
        },
    ];
};

const observedSubtotal = ({ text, locale }: RecapContext, amounts: number[], count: number): string => {
    const sum = amounts.reduce((total, amount) => total + amount, 0);
    if (!amounts.length || !Number.isSafeInteger(sum)) return text.common.unknown;
    const missing = count - amounts.length;
    return `${formatSignedCopper(sum, false, locale)}${missing ? fillTemplate(text.gold.lowerBound, { count: missing }) : ''}`;
};

export const goldBlock = (context: RecapContext, characters: CharacterDirectoryEntry[], period: RecapPeriod, inPeriod: InPeriod, formatAt: FormatAt): RecapBlock => {
    const { text, locale } = context;
    const before: number[] = [];
    const during: number[] = [];
    const rows = characters.map(character => {
        const { name, currencyCopper, currencyObservedAt } = character;
        let start = text.common.unknown;
        let end = text.common.unknown;
        if (currencyCopper != null && Number.isSafeInteger(currencyCopper) && currencyObservedAt != null && Number.isFinite(+new Date(currencyObservedAt))) {
            const evidence = fillTemplate(text.gold.observed, { amount: formatSignedCopper(currencyCopper, false, locale), at: formatAt(currencyObservedAt) });
            if (dateInZone(new Date(currencyObservedAt), period.timeZone) < period.start) {
                start = evidence;
                before.push(currencyCopper);
            } else if (inPeriod(currencyObservedAt)) {
                end = evidence;
                during.push(currencyCopper);
            }
        }
        return fillTemplate(text.gold.row, { name, start, end });
    });
    return {
        title: text.gold.title,
        source: text.gold.source,
        empty: during.length === 0,
        summary: before.length || during.length ? fillTemplate(text.gold.summary, { start: observedSubtotal(context, before, characters.length), end: observedSubtotal(context, during, characters.length) }) : undefined,
        rows,
        note: text.gold.note,
    };
};

export const alertsBlock = (context: Pick<RecapContext, 'text' | 'notificationCategories'>, alerts: FiredAlert[], inPeriod: InPeriod, formatAt: FormatAt): RecapBlock =>
    observedAlertsBlock(context, alerts.filter(alert => inPeriod(alert.firedAt)), formatAt);

export const observedAlertsBlock = ({ text, notificationCategories }: Pick<RecapContext, 'text' | 'notificationCategories'>, fired: FiredAlert[], formatAt: FormatAt): RecapBlock => ({
    title: text.alerts.title,
    source: text.alerts.source,
    empty: fired.length === 0,
    rows: fired.map(alert => fillTemplate(text.alerts.row, { at: formatAt(alert.firedAt), category: notificationCategories[alert.kind] ?? alert.kind, title: alert.title, detail: alert.detail })),
    note: text.alerts.note,
});

export const cooldownBlock = ({ text }: RecapContext, records: CharacterProfessionRecords[], inPeriod: InPeriod, formatAt: FormatAt, nameOf: NameOf): RecapBlock => {
    const rows = records.flatMap(record => record.cooldowns
        .filter(cooldown => inPeriod(cooldown.recordedAt))
        .map(cooldown => fillTemplate(text.cooldowns.row, { at: formatAt(cooldown.recordedAt), character: nameOf(record.id), group: cooldown.cooldownGroup })));
    return {
        title: text.cooldowns.title,
        source: text.cooldowns.source,
        empty: rows.length === 0,
        rows,
        note: text.cooldowns.note,
    };
};

export const playedTimeBlock = ({ text }: RecapContext, characters: CharacterPlayedTimeRow[], period: RecapPeriod, inPeriod: InPeriod, formatAt: FormatAt): RecapBlock => {
    let total = 0;
    let counted = 0;
    const unknown = text.common.unknown;
    const rows = characters.flatMap(character => {
        const observations = [...character.playedObservations].sort((left, right) => +new Date(left.at) - +new Date(right.at));
        const during = observations.filter(observation => inPeriod(observation.at));
        if (during.length === 0) return [];
        const before = observations.filter(observation => dateInZone(new Date(observation.at), period.timeZone) < period.start);
        const start = before.length ? before[before.length - 1] : during[0];
        const end = during[during.length - 1];
        if (start === end) return [fillTemplate(text.played.single, { name: character.name, at: formatAt(end.at) })];
        const seconds = end.totalPlayedSeconds - start.totalPlayedSeconds;
        if (!Number.isSafeInteger(seconds) || seconds < 0) return [fillTemplate(text.played.decreased, { name: character.name })];
        total += seconds;
        counted++;
        return [fillTemplate(text.played.row, {
            name: character.name,
            duration: formatDuration(seconds, unknown),
            start: formatAt(start.at),
            end: formatAt(end.at),
            startsBefore: before.length ? text.played.startsBefore : '',
        })];
    });
    return {
        title: text.played.title,
        source: text.played.source,
        empty: rows.length === 0,
        summary: counted ? fillTemplate(text.played.summary, { duration: formatDuration(total, unknown), count: counted, characters: characterNoun(text, counted) }) : undefined,
        rows,
        note: text.played.note,
    };
};

export const importsBlock = (context: Pick<RecapContext, 'text'>, batches: ImportBatch[], inPeriod: InPeriod, formatAt: FormatAt): RecapBlock =>
    observedImportsBlock(context, batches.filter(batch => inPeriod(batch.importedAt))
        .sort((left, right) => +new Date(right.importedAt) - +new Date(left.importedAt)), formatAt);

export const observedImportsBlock = ({ text }: Pick<RecapContext, 'text'>, imported: ImportBatch[], formatAt: FormatAt): RecapBlock => ({
    title: text.imports.title,
    source: text.imports.source,
    empty: imported.length === 0,
    summary: imported.length ? fillTemplate(text.imports.summary, { count: imported.length }) : undefined,
    rows: imported.map(batch =>
        fillTemplate(text.imports.row, {
            at: formatAt(batch.importedAt),
            count: batch.characterCount,
            characters: characterNoun(text, batch.characterCount),
            kind: batch.isDemo ? text.imports.demo : text.imports.account,
        })),
});

interface CurrencySnapshotView {
    at: Date;
    source?: string | null;
    rows: Map<number, { name?: string | null; quantity: number }>;
}

const snapshotsOf = (history: CharacterCurrencyHistory): CurrencySnapshotView[] => history.snapshots
    .map(snapshot => ({
        at: snapshot.observedAt,
        source: snapshot.source,
        rows: new Map(snapshot.balances.map(balance => [balance.currencyId, { name: balance.name, quantity: balance.quantity }])),
    }))
    .filter(snapshot => Number.isFinite(+new Date(snapshot.at)))
    .sort((left, right) => +new Date(left.at) - +new Date(right.at));

/**
 * Balance changes per character and currency. Both ends must be listed rows of snapshots from the same original source;
 * a missing row, a different source or a single observation never becomes a zero or a delta.
 */
export const currencyBlock = ({ text, locale }: RecapContext, histories: CharacterCurrencyHistory[], period: RecapPeriod, inPeriod: InPeriod, formatAt: FormatAt, nameOf: NameOf): RecapBlock => {
    const quantity = (value: number) => value.toLocaleString(locale);
    const signed = (value: number) => value.toLocaleString(locale, { signDisplay: 'exceptZero' });
    let changed = 0;
    const rows = histories.flatMap(history => {
        const snapshots = snapshotsOf(history);
        const during = snapshots.filter(snapshot => inPeriod(snapshot.at));
        const end = during[during.length - 1];
        if (!end) return [];
        const name = nameOf(history.id);
        const rowsFor = [...end.rows.entries()].sort(([left], [right]) => left - right);
        return rowsFor.map(([currencyId, endRow]) => {
            const currency = endRow.name ?? fillTemplate(text.currencies.fallback, { id: currencyId });
            const sameSource = (snapshot: CurrencySnapshotView) => snapshot !== end && snapshot.source === end.source
                && snapshot.rows.has(currencyId) && +new Date(snapshot.at) < +new Date(end.at);
            const before = snapshots.filter(snapshot => sameSource(snapshot) && dateInZone(new Date(snapshot.at), period.timeZone) < period.start);
            const startsInPeriod = before.length === 0;
            const start = startsInPeriod ? during.find(snapshot => sameSource(snapshot)) : before[before.length - 1];
            if (!start) return fillTemplate(text.currencies.single, { name, currency, quantity: quantity(endRow.quantity), at: formatAt(end.at) });
            const startQuantity = start.rows.get(currencyId)!.quantity;
            const delta = endRow.quantity - startQuantity;
            if (!Number.isSafeInteger(delta)) return fillTemplate(text.currencies.single, { name, currency, quantity: quantity(endRow.quantity), at: formatAt(end.at) });
            changed++;
            return fillTemplate(text.currencies.row, {
                name, currency, delta: signed(delta), start: quantity(startQuantity), end: quantity(endRow.quantity),
                startAt: formatAt(start.at), endAt: formatAt(end.at),
                startsInPeriod: startsInPeriod ? text.currencies.startsInPeriod : '',
            });
        });
    });
    return {
        title: text.currencies.title,
        source: text.currencies.source,
        empty: rows.length === 0,
        summary: rows.length ? fillTemplate(text.currencies.summary, { changed, observed: rows.length }) : undefined,
        rows,
        note: text.currencies.note,
    };
};

/** Sends the addon recorded inside the period. A log that cannot cover the whole period says so instead of implying zero. */
export const sentMailBlock = ({ text, locale }: RecapContext, logs: SentMailLog[], period: RecapPeriod, inPeriod: InPeriod, formatAt: FormatAt): RecapBlock => {
    let total = 0;
    const rows = [...logs].sort((left, right) => left.senderName.localeCompare(right.senderName, locale)).flatMap(log => {
        const sent = log.records.filter(record => inPeriod(record.sentAt));
        const windowStart = new Date(+new Date(log.observedAt) - log.retentionDays * 86400000);
        const limited = dateInZone(windowStart, period.timeZone) > period.start || log.records.length >= log.maximumRecords;
        if (!sent.length && !limited) return [];
        total += sent.length;
        const limit = limited ? text.mail.limited : '';
        if (!sent.length) return [fillTemplate(text.mail.none, { name: log.senderName, at: formatAt(log.observedAt), limited: limit })];
        const money = sent.reduce((sum, record) => sum + record.moneyCopper, 0);
        const cod = sent.reduce((sum, record) => sum + record.codCopper, 0);
        return [fillTemplate(text.mail.row, {
            name: log.senderName,
            count: sent.length,
            items: sent.reduce((sum, record) => sum + record.itemQuantity, 0).toLocaleString(locale),
            money: formatSignedCopper(money, false, locale),
            cod: formatSignedCopper(cod, false, locale),
            at: formatAt(log.observedAt),
            limited: limit,
        })];
    });
    return {
        title: text.mail.title,
        source: text.mail.source,
        empty: rows.length === 0,
        summary: total ? fillTemplate(text.mail.summary, { count: total }) : undefined,
        rows,
        note: text.mail.note,
    };
};

/** Sends from the period that are still unmatched by a newer complete inbox observation as of now (not as of the period's end). */
export const mailInTransitBlock = ({ text, locale }: RecapContext, mail: InTransitMail[], inPeriod: InPeriod, formatAt: FormatAt): RecapBlock => {
    const sent = mail.filter(item => inPeriod(item.sentAt)).sort((left, right) => +new Date(right.sentAt) - +new Date(left.sentAt));
    return {
        title: text.transit.title,
        source: text.transit.source,
        empty: sent.length === 0,
        summary: sent.length ? fillTemplate(text.transit.summary, { count: sent.length }) : undefined,
        rows: sent.map(item => fillTemplate(text.transit.row, {
            at: formatAt(item.sentAt),
            sender: item.senderName,
            recipient: item.recipientRealm ? `${item.recipientName}-${item.recipientRealm}` : item.recipientName,
            items: item.items.reduce((sum, row) => sum + row.quantity, 0).toLocaleString(locale),
        })),
        note: text.transit.note,
    };
};

interface GoalStateRead { goalId: { toString(): string }; state?: GoalState; status?: GoldGoalStatus }
interface GoalStates { tree: GoalStateRead[]; gold: GoalStateRead[] }

const goalState = (milestone: GoalMilestone, states?: GoalStates): 'open' | 'done' | 'unknown' => {
    const goals = milestone.kind === GoalKind.gold ? states?.gold : states?.tree;
    const read = goals?.find(item => item.goalId.toString() === milestone.goalId.toString());
    if (!read) return 'unknown';
    if (milestone.kind === GoalKind.gold) return read.status === GoldGoalStatus.reached ? 'done' : read.status === GoldGoalStatus.unknown ? 'unknown' : 'open';
    return read.state === GoalState.reached || read.state === GoalState.markedDone ? 'done' : read.state === GoalState.open ? 'open' : 'unknown';
};

/**
 * Goals added, reached, marked done, or past their deadline and still open in the period. "Reached" is the time the app
 * first saw the goal reached (a goal's state is composed on read), never when it happened and never the player's mark;
 * a goal reached without a recorded sighting has no time and is counted apart. Without current states only dated
 * milestones are listed. Archived or closed goals are gone from the lists.
 */
export const goalMilestonesBlock = ({ text }: Pick<RecapContext, 'text'>, milestones: GoalMilestone[], inPeriod: InPeriod, formatAt: FormatAt, states?: GoalStates): RecapBlock => {
    const stateOf = (milestone: GoalMilestone) => goalState(milestone, states);
    const kindName = (milestone: GoalMilestone) => milestone.kind === GoalKind.gold ? text.goals.gold : text.goals.account;
    const line = (milestone: GoalMilestone, event: string, at: Date | null | undefined) =>
        fillTemplate(text.goals.row, { kind: kindName(milestone), name: milestone.name, event, at: at ? formatAt(at) : text.common.unknown });
    const entries = milestones.flatMap(milestone => {
        const found: { at: Date; row: string }[] = [];
        if (milestone.reachedObservedAt && inPeriod(milestone.reachedObservedAt)) found.push({ at: milestone.reachedObservedAt, row: line(milestone, text.goals.reached, milestone.reachedObservedAt) });
        if (milestone.markedDoneAt && inPeriod(milestone.markedDoneAt)) found.push({ at: milestone.markedDoneAt, row: line(milestone, text.goals.markedDone, milestone.markedDoneAt) });
        const deadline = states ? milestone.deadline : undefined;
        if (deadline && inPeriod(deadline)) {
            const state = stateOf(milestone);
            if (state !== 'done') found.push({ at: deadline, row: line(milestone, state === 'open' ? text.goals.deadlineOpen : text.goals.deadlineUnknown, deadline) });
        }
        if (inPeriod(milestone.definedAt)) found.push({ at: milestone.definedAt, row: line(milestone, text.goals.added, milestone.definedAt) });
        return found;
    }).sort((left, right) => +new Date(left.at) - +new Date(right.at));
    const untimed = milestones.filter(milestone => milestone.reachedObservedAt == null && milestone.markedDoneAt == null && stateOf(milestone) === 'done').length;
    return {
        title: text.goals.title,
        source: text.goals.source,
        empty: entries.length === 0,
        summary: entries.length ? fillTemplate(text.goals.summary, { count: entries.length }) : undefined,
        rows: entries.map(entry => entry.row),
        note: `${text.goals.note}${untimed ? fillTemplate(text.goals.untimed, { count: untimed }) : ''}`,
    };
};

export const goalsBlock = (context: RecapContext, milestones: GoalMilestone[], tree: GoalStateRead[], gold: GoalStateRead[], inPeriod: InPeriod, formatAt: FormatAt) =>
    goalMilestonesBlock(context, milestones, inPeriod, formatAt, { tree, gold });

/** Sold, expired and cancelled counts per item for the period. A rate needs the server's minimum number of outcomes. */
export const auctionOutcomesBlock = ({ text, locale }: Pick<RecapContext, 'text' | 'locale'>, outcomes: AuctionOutcomePeriod | undefined): RecapBlock => {
    const rows = outcomes?.rows ?? [];
    const minimum = outcomes?.minimumOutcomes ?? 10;
    const percent = (value: number) => (value).toLocaleString(locale, { style: 'percent', maximumFractionDigits: 0 });
    return {
        title: text.auctions.title,
        source: text.auctions.source,
        empty: rows.length === 0 && !outcomes?.inputError,
        summary: rows.length ? fillTemplate(text.auctions.summary, {
            sold: rows.reduce((sum, row) => sum + row.sold, 0), expired: rows.reduce((sum, row) => sum + row.expired, 0),
            cancelled: rows.reduce((sum, row) => sum + row.cancelled, 0), items: rows.length,
        }) : undefined,
        rows: rows.map(row => fillTemplate(text.auctions.row, {
            item: row.itemName ?? (row.itemId == null ? text.auctions.unnamed : fillTemplate(text.auctions.fallback, { id: row.itemId })),
            sold: row.sold, expired: row.expired, cancelled: row.cancelled,
            sources: [row.usesJournalator && text.auctions.journalator, row.usesAtlasMail && text.auctions.atlasMail].filter(Boolean).join(' + '),
            rate: row.sampleSize >= minimum ? fillTemplate(text.auctions.rate, { rate: percent(row.sellThrough) }) : fillTemplate(text.auctions.noRate, { minimum }),
        })),
        note: outcomes?.inputError ?? (outcomes?.isDemo ? text.auctions.demo : text.auctions.note),
    };
};
