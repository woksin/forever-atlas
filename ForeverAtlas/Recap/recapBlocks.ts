// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ImportBatch } from '../Accounts/Import/History/History';
import { dateInZone } from '../Agenda/Week/weekItems';
import { JourneyMoment, JourneyMomentKind } from '../Characters/Journey/JourneyMoment';
import { describeMoment } from '../Characters/Journey/Timeline/JourneyPanel';
import { CharacterDirectoryEntry } from '../Characters/Roster/Directory/Directory';
import { formatDuration, formatRate, formatSignedCopper } from '../Farming/money';
import { FarmSessionView } from '../Farming/Sessions/Journal/Journal';
import { CashDirection } from '../Ledger/CashDirection';
import { categoryLabels } from '../Ledger/labels';
import { LedgerPeriod } from '../Ledger/Statement/Period/Period';
import { FiredAlert } from '../Notifications/AlertHistory/Listing/Listing';
import { notificationCategoryLabel } from '../Notifications/NotificationCategory';
import { CharacterProfessionRecords } from '../Professions/Matrix/Records/Records';
import { CharacterPlayedTimeRow } from '../Progression/Leveling/PlayedTime/PlayedTime';
import { RecapPeriod } from './recapPeriod';

export interface RecapBlock {
    title: string;
    source: string;
    summary?: string;
    rows?: string[];
    note?: string;
    empty?: boolean;
    status?: 'loading' | 'unavailable';
}

export const noData = 'No data for this week.';
export const unavailable = 'This source could not be loaded.';

type FormatAt = (date: Date) => string;
type InPeriod = (date: Date | null | undefined) => boolean;
type NameOf = (id: CharacterDirectoryEntry['id'] | null | undefined) => string;

export const ledgerBlock = (ledger?: LedgerPeriod): RecapBlock => ({
    title: 'Realized ledger',
    source: 'Ledger statement; counted cash flows only (no samples, linked duplicates, transfers, pending sales or estimated loot).',
    summary: ledger?.netCopper == null ? undefined : `Realized net: ${formatSignedCopper(ledger.netCopper, true)}`,
    rows: (ledger?.byCategory ?? []).slice(0, 5).map(item => {
        const income = item.direction === CashDirection.income;
        return `${categoryLabels[item.category] ?? 'Other'} (${income ? 'income' : 'expense'}): ${formatSignedCopper(income ? item.copper : -item.copper, true)}`;
    }),
    note: ledger?.inputError ?? (ledger?.byCategory?.length ? 'Top categories by recorded cash moved, up to five.' : undefined),
    empty: ledger?.netCopper == null && !ledger?.inputError,
});

export const farmBlock = (sessions: FarmSessionView[], inPeriod: InPeriod, formatAt: FormatAt, nameOf: NameOf): RecapBlock => {
    const ended = sessions.filter(session => !session.isSample && session.endedAt != null && inPeriod(session.endedAt));
    const timed = ended.filter(session => session.activeSeconds != null);
    const time = timed.length ? formatDuration(timed.reduce((sum, session) => sum + session.activeSeconds!, 0)) : 'unknown';
    const missing = ended.length - timed.length;
    return {
        title: 'Farm sessions',
        source: 'Farming journal; non-sample sessions by end date, with recorded active time and realized gold/hour.',
        summary: ended.length ? `${ended.length} completed · Active time ${time}${missing ? ` (${missing} without recorded time)` : ''}` : undefined,
        empty: ended.length === 0,
        rows: ended.sort((left, right) => +new Date(right.endedAt!) - +new Date(left.endedAt!)).map(session =>
            `${formatAt(session.endedAt!)} · ${nameOf(session.characterId)} · ${session.routeName ?? 'Farm session'} · ${formatDuration(session.activeSeconds)} active · ${formatRate(session.realizedCopperPerHour)} realized rate`),
    };
};

export interface NamedMoment {
    name: string;
    moment: JourneyMoment;
}

export const journeyBlocks = (moments: NamedMoment[], formatAt: FormatAt): RecapBlock[] => {
    const questKind = JourneyMomentKind.questTurnedIn;
    const sorted = [...moments].sort((left, right) => +new Date(right.moment.occurredAt) - +new Date(left.moment.occurredAt));
    const journey = sorted.filter(({ moment }) => moment.kind !== questKind);
    const quests = sorted.filter(({ moment }) => moment.kind === questKind);
    const describe = ({ name, moment }: NamedMoment) => `${formatAt(moment.occurredAt)} · ${name} · ${describeMoment(moment)}`;
    return [
        {
            title: 'Journey moments',
            source: 'AutoBiographer timeline; game timestamps for level-ups, deaths, first zone and subzone visits, and boss kills.',
            rows: journey.map(describe),
            empty: journey.length === 0,
        },
        {
            title: 'Quest completions',
            source: 'AutoBiographer timeline; dated quest turn-ins.',
            summary: quests.length ? `${quests.length} recorded turn-ins` : undefined,
            rows: quests.map(describe),
            empty: quests.length === 0,
            note: 'Turn-ins are not an overall completion delta. The quest journal does not retain historical snapshot totals.',
        },
    ];
};

const observedSubtotal = (amounts: number[], count: number): string => {
    const sum = amounts.reduce((total, amount) => total + amount, 0);
    if (!amounts.length || !Number.isSafeInteger(sum)) return 'unknown';
    const missing = count - amounts.length;
    return `${formatSignedCopper(sum)}${missing ? ` (lower bound; ${missing} unobserved)` : ''}`;
};

export const goldBlock = (characters: CharacterDirectoryEntry[], period: RecapPeriod, inPeriod: InPeriod, formatAt: FormatAt): RecapBlock => {
    const before: number[] = [];
    const during: number[] = [];
    const rows = characters.map(character => {
        const { name, currencyCopper, currencyObservedAt } = character;
        let start = 'unknown';
        let end = 'unknown';
        if (currencyCopper != null && Number.isSafeInteger(currencyCopper) && currencyObservedAt != null && Number.isFinite(+new Date(currencyObservedAt))) {
            const evidence = `${formatSignedCopper(currencyCopper)} (observed ${formatAt(currencyObservedAt)})`;
            if (dateInZone(new Date(currencyObservedAt), period.timeZone) < period.start) {
                start = evidence;
                before.push(currencyCopper);
            } else if (inPeriod(currencyObservedAt)) {
                end = evidence;
                during.push(currencyCopper);
            }
        }
        return `${name} · Start: ${start} · End: ${end}`;
    });
    return {
        title: 'Observed gold',
        source: 'Character directory; most recent retained coin observation per character. Missing balances never count as zero.',
        empty: during.length === 0,
        summary: before.length || during.length ? `Observed subtotals · Start: ${observedSubtotal(before, characters.length)} · End: ${observedSubtotal(during, characters.length)}` : undefined,
        rows,
        note: 'Start uses observations before the window; end uses observations within it. A newer import can replace an older observation. Unknown balances are not carried forward, and no historical change is inferred.',
    };
};

export const alertsBlock = (alerts: FiredAlert[], inPeriod: InPeriod, formatAt: FormatAt): RecapBlock => {
    const fired = alerts.filter(alert => inPeriod(alert.firedAt));
    return {
        title: 'Alerts fired',
        source: 'Workspace alert history; browser alerts recorded while Forever Atlas was open.',
        empty: fired.length === 0,
        rows: fired.map(alert => `${formatAt(alert.firedAt)} · ${notificationCategoryLabel(alert.kind)} · ${alert.title}: ${alert.detail}`),
        note: 'Past alerts were not backfilled. Alerts that were not dispatched or could not be saved are not counted.',
    };
};

export const cooldownBlock = (records: CharacterProfessionRecords[], inPeriod: InPeriod, formatAt: FormatAt, nameOf: NameOf): RecapBlock => {
    const rows = records.flatMap(record => record.cooldowns
        .filter(cooldown => inPeriod(cooldown.recordedAt))
        .map(cooldown => `${formatAt(cooldown.recordedAt)} · ${nameOf(record.id)} · ${cooldown.cooldownGroup} (timer recorded)`));
    return {
        title: 'Profession cooldowns',
        source: 'Profession records; latest manual timer record per character and cooldown group, by recording date.',
        empty: rows.length === 0,
        rows,
        note: 'These are timer records, not confirmed uses. The app does not keep a cooldown-use history.',
    };
};

export const playedTimeBlock = (characters: CharacterPlayedTimeRow[], period: RecapPeriod, inPeriod: InPeriod, formatAt: FormatAt): RecapBlock => {
    let total = 0;
    let counted = 0;
    const rows = characters.flatMap(character => {
        const observations = [...character.playedObservations].sort((left, right) => +new Date(left.at) - +new Date(right.at));
        const during = observations.filter(observation => inPeriod(observation.at));
        if (during.length === 0) return [];
        const before = observations.filter(observation => dateInZone(new Date(observation.at), period.timeZone) < period.start);
        const start = before.length ? before[before.length - 1] : during[0];
        const end = during[during.length - 1];
        if (start === end) return [`${character.name} · one /played observation (${formatAt(end.at)}); no change can be derived`];
        const seconds = end.totalPlayedSeconds - start.totalPlayedSeconds;
        if (!Number.isSafeInteger(seconds) || seconds < 0) return [`${character.name} · unknown (the observed total decreased)`];
        total += seconds;
        counted++;
        return [`${character.name} · +${formatDuration(seconds)} played · ${formatAt(start.at)} to ${formatAt(end.at)}${before.length ? ' (starts before this period)' : ''}`];
    });
    return {
        title: 'Time played',
        source: 'Addon played-time observations; differences between the totals the game reported after /played.',
        empty: rows.length === 0,
        summary: counted ? `Observed increase: ${formatDuration(total)} across ${counted} ${counted === 1 ? 'character' : 'characters'}` : undefined,
        rows,
        note: 'Only time between two /played observations is counted. A span that starts before the period includes time played before it; time after the last observation is not included.',
    };
};

export const importsBlock = (batches: ImportBatch[], inPeriod: InPeriod, formatAt: FormatAt): RecapBlock => {
    const imported = batches.filter(batch => inPeriod(batch.importedAt));
    return {
        title: 'Imports made',
        source: 'Account import history; time accepted by Forever Atlas, not when exported from the game.',
        empty: imported.length === 0,
        summary: imported.length ? `${imported.length} account import batches` : undefined,
        rows: imported.sort((left, right) => +new Date(right.importedAt) - +new Date(left.importedAt)).map(batch =>
            `${formatAt(batch.importedAt)} · ${batch.characterCount} ${batch.characterCount === 1 ? 'character' : 'characters'} · ${batch.isDemo ? 'Demo import' : 'Account import'}`),
    };
};
