// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Tag } from '@cratis/components/Display';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { GoalMeasure } from '../GoalMeasure';
import { goalTreeText } from '../goalTreeText';
import type { GoalPace } from './GoalPace';
import { GoalPaceReason } from './GoalPaceReason';
import { GoalPaceState } from './GoalPaceState';

const reasonKey = {
    [GoalPaceReason.none]: 'insufficientHistory',
    [GoalPaceReason.missingObservation]: 'missingObservation',
    [GoalPaceReason.insufficientHistory]: 'insufficientHistory',
    [GoalPaceReason.mixedProfessionSources]: 'mixedProfessionSources',
    [GoalPaceReason.missingStandingSpans]: 'missingStandingSpans',
    [GoalPaceReason.deadlinePassed]: 'deadlinePassed',
    [GoalPaceReason.rangeCrossesDeadline]: 'rangeCrossesDeadline',
} as const;

export const GoalPaceChip = ({ pace, measure }: { pace: GoalPace; measure: GoalMeasure }) => {
    const { pace: text } = useTranslation(goalTreeText);
    const format = useMessageFormat();
    const number = new Intl.NumberFormat(format.locale, { maximumSignificantDigits: 3 });
    const day = new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium', timeZone: 'UTC' });
    const rate = (value: number): string => format.fill(text.rates[measure === GoalMeasure.gold ? 'gold' : measure === GoalMeasure.level ? 'level' : 'points'], {
        value: number.format(measure === GoalMeasure.gold ? value / 10_000 : value),
    });
    const from = pace.projectedFrom && day.format(new Date(pace.projectedFrom));
    const to = pace.projectedTo && day.format(new Date(pace.projectedTo));
    const projection = from && to && from !== to ? format.fill(text.range, { from, to }) :
        from && format.fill(to ? text.date : text.fromDate, { at: from });
    return <div className='goals-row'>
        {pace.state === GoalPaceState.onTrack && <Tag severity='success' value={text.onTrack} />}
        {pace.state === GoalPaceState.behind && <Tag severity='warn' value={pace.neededPerDay != null && pace.observedPerDay != null
            ? format.fill(text.behindAtRate, { needed: rate(pace.neededPerDay), observed: rate(pace.observedPerDay) })
            : format.fill(text.behindBecause, { reason: text.reasons[reasonKey[pace.reason]] })} />}
        {pace.state === GoalPaceState.unknown && <Tag severity='secondary' value={format.fill(text.unknown, { reason: text.reasons[reasonKey[pace.reason]] })} />}
        {projection && <span className='goals-caption goals-secondary'>{projection}</span>}
    </div>;
};
