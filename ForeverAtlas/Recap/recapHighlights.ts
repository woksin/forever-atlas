// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { formatSignedCopper } from '../Farming/money';
import { formatRange } from '../Design/evidence';
import { FarmSessionView } from '../Farming/Sessions/Journal/Journal';
import { LedgerReview } from '../Ledger/Statement/Review/Review';
import { fillTemplate } from '../Localization/fillTemplate';
import { CharacterPlayedTimeRow } from '../Progression/Leveling/PlayedTime/PlayedTime';
import { CharacterMoment } from './CharacterMoment';
import { RecapEvidence } from './RecapEvidence';
import { RecapSample } from './RecapSample';
import { recapActivity } from './recapActivity';
import { RecapBlock, RecapContext } from './recapBlocks';
import { RecapPeriod } from './recapPeriod';
import { RecapText } from './recapText';
import { showBestBesideThin, thinStartThreshold } from './thinStart';

type Source<T> = { data: T; status: RecapBlock['status'] };

type Metric = RecapEvidence & {
    label: RecapText['highlights']['cash'];
    format: (amount: number, delta?: boolean) => string;
    status: RecapBlock['status'];
};

const ledgerActivity = (ledger: LedgerReview | undefined): RecapEvidence => {
    const amount = ledger?.current?.netCopper;
    const count = ledger?.current?.byCategory?.reduce((sum, item) => sum + item.entries, 0) ?? 0;
    return {
        current: amount == null ? undefined : { amount, count },
        previous: ledger?.previous ? { amount: ledger.previous.netCopper, count: ledger.previous.count } : undefined,
        best: ledger?.best ? { start: ledger.best.start, end: ledger.best.end, sample: { amount: ledger.best.sample.netCopper, count: ledger.best.sample.count } } : undefined,
    };
};

const formatSeconds = (seconds: number, locale: string, delta = false): string => {
    const absolute = Math.abs(seconds);
    const unitText = (value: number, unit: string) => value.toLocaleString(locale, { style: 'unit', unit, unitDisplay: 'narrow' });
    const hours = Math.floor(absolute / 3600);
    const minutes = Math.floor(absolute / 60) % 60;
    const remainder = absolute % 60;
    const duration = [hours && unitText(hours, 'hour'), minutes && unitText(minutes, 'minute'), (remainder || absolute === 0) && unitText(remainder, 'second')]
        .filter(Boolean).join(' ');
    return `${seconds < 0 ? '−' : delta && seconds > 0 ? '+' : ''}${duration}`;
};

const sampleText = (sample: RecapSample, metric: Metric, context: RecapContext): string => {
    const { amount, count } = sample;
    return fillTemplate(context.text.highlights.sample, {
        value: metric.format(amount), count: count.toLocaleString(context.locale), unit: count === 1 ? metric.label.one : metric.label.many,
    });
};

const metricRow = (context: RecapContext, metric: Metric, describe: () => string): string => {
    const { section, highlights } = context.text;
    const value = metric.status === 'loading' ? section.loading : metric.status === 'unavailable' ? section.unavailable : describe();
    return fillTemplate(highlights.metric, { metric: metric.label.title, value });
};

const comparison = (context: RecapContext, metric: Metric, hasPreviousRange: boolean): string => metricRow(context, metric, () => {
    const { highlights } = context.text;
    const { current, previous } = metric;
    const difference = current && previous ? current.amount - previous.amount : undefined;
    const values = fillTemplate(highlights.values, {
        current: current ? sampleText(current, metric, context) : highlights.noCurrent,
        previous: previous ? sampleText(previous, metric, context) : hasPreviousRange ? highlights.noPrevious : highlights.noPreviousRange,
    });
    const row = difference == null || !Number.isSafeInteger(difference) ? values
        : fillTemplate(highlights.withDelta, { values, delta: metric.format(difference, true) });
    const { best } = metric;
    return best && showBestBesideThin(current, best.sample)
        ? fillTemplate(highlights.thinBest, {
            row, threshold: thinStartThreshold.toLocaleString(context.locale),
            best: fillTemplate(highlights.best, { range: formatRange(best.start, best.end, context.locale), value: sampleText(best.sample, metric, context) }),
        })
        : row;
});

const record = (context: RecapContext, metric: Metric): string => metricRow(context, metric, () => {
    const { highlights } = context.text;
    const { best } = metric;
    return best ? fillTemplate(highlights.best, { range: formatRange(best.start, best.end, context.locale), value: sampleText(best.sample, metric, context) }) : highlights.noBest;
});

type HighlightReads = {
    ledger: Source<LedgerReview | undefined>;
    sessions: Source<FarmSessionView[]>;
    played: Source<CharacterPlayedTimeRow[]>;
    journey: Source<CharacterMoment[]>;
};

// With either level-up source unavailable the combined total would silently undercount.
const levelStatus = (played: RecapBlock['status'], journey: RecapBlock['status']): RecapBlock['status'] =>
    played === 'unavailable' || journey === 'unavailable' ? 'unavailable' : played ?? journey;

export const recapHighlights = (context: RecapContext, period: RecapPeriod, now: Date, isDemo: boolean, reads: HighlightReads): RecapBlock[] => {
    const { text: { highlights }, locale } = context;
    const comparisonBlock = { title: highlights.compareTitle, source: highlights.source };
    const recordsBlock = { title: highlights.recordsTitle, source: highlights.source };
    if (isDemo) return [comparisonBlock, recordsBlock].map(block => ({ ...block, note: highlights.demo }));

    const { ledger, sessions, played, journey } = reads;
    const activity = recapActivity(period, now, sessions.data, played.data, journey.data);
    const seconds = (amount: number, delta?: boolean) => formatSeconds(amount, locale, delta);
    const count = (amount: number, delta?: boolean) => amount.toLocaleString(locale, { signDisplay: delta ? 'exceptZero' : 'auto' });
    const cash = (amount: number, delta?: boolean) => formatSignedCopper(amount, delta, locale);
    const ledgerStatus = ledger.data?.current?.inputError ? 'unavailable' : ledger.status;
    const metrics: Metric[] = [
        { ...ledgerActivity(ledger.data), label: highlights.cash, status: ledgerStatus, format: cash },
        { ...activity.farm, label: highlights.farm, status: sessions.status, format: seconds },
        { ...activity.levels, label: highlights.levels, status: levelStatus(played.status, journey.status), format: count },
        { ...activity.played, label: highlights.played, status: played.status, format: seconds },
        { ...activity.quests, label: highlights.quests, status: journey.status, format: count },
    ];
    const previous = activity.previous;
    return [
        {
            ...comparisonBlock,
            summary: previous && fillTemplate(highlights.previousRange, { range: formatRange(previous.start, previous.end, locale) }),
            rows: metrics.map(metric => comparison(context, metric, previous != null)),
            note: highlights.compareNote,
        },
        { ...recordsBlock, rows: metrics.map(metric => record(context, metric)), note: highlights.recordsNote },
    ];
};
