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
import { LedgerCategory } from '../Ledger/LedgerCategory';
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

export const ledgerBlock = ({ text, locale, ledgerCategories }: RecapContext, ledger?: LedgerPeriod): RecapBlock => ({
    title: text.ledger.title,
    source: text.ledger.source,
    summary: ledger?.netCopper == null ? undefined : fillTemplate(text.ledger.net, { amount: formatSignedCopper(ledger.netCopper, true, locale) }),
    rows: (ledger?.byCategory ?? []).slice(0, 5).map(item => {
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

export const alertsBlock = ({ text, notificationCategories }: RecapContext, alerts: FiredAlert[], inPeriod: InPeriod, formatAt: FormatAt): RecapBlock => {
    const fired = alerts.filter(alert => inPeriod(alert.firedAt));
    return {
        title: text.alerts.title,
        source: text.alerts.source,
        empty: fired.length === 0,
        rows: fired.map(alert => fillTemplate(text.alerts.row, { at: formatAt(alert.firedAt), category: notificationCategories[alert.kind] ?? alert.kind, title: alert.title, detail: alert.detail })),
        note: text.alerts.note,
    };
};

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

export const importsBlock = ({ text }: RecapContext, batches: ImportBatch[], inPeriod: InPeriod, formatAt: FormatAt): RecapBlock => {
    const imported = batches.filter(batch => inPeriod(batch.importedAt));
    return {
        title: text.imports.title,
        source: text.imports.source,
        empty: imported.length === 0,
        summary: imported.length ? fillTemplate(text.imports.summary, { count: imported.length }) : undefined,
        rows: imported.sort((left, right) => +new Date(right.importedAt) - +new Date(left.importedAt)).map(batch =>
            fillTemplate(text.imports.row, {
                at: formatAt(batch.importedAt),
                count: batch.characterCount,
                characters: characterNoun(text, batch.characterCount),
                kind: batch.isDemo ? text.imports.demo : text.imports.account,
            })),
    };
};
