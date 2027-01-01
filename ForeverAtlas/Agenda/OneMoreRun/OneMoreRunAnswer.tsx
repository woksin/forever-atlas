// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { HeadlineCard } from '../../Design/HeadlineCard';
import { formatDuration } from '../../Farming/money';
import { fillTemplate } from '../../Localization/fillTemplate';
import { formatRunClock } from './oneMoreRun';
import type { OneMoreRunPlan } from './OneMoreRunPlan';
import { oneMoreRunText } from './oneMoreRunText';

export const OneMoreRunAnswer = ({ plan }: { plan: OneMoreRunPlan }) => {
    const text = useTranslation(oneMoreRunText);
    const locale = useLocale()?.formatLocale;
    const { fit, total, verdict, untilStop, typicalEnd, latestTypicalStart, latestLongestStart, typicalRuns } = plan;
    const count = (value: number) => value.toLocaleString(locale);
    const timed = (template: string, minute: number) => fillTemplate(template, { time: formatRunClock(minute, locale) });
    const basis = total === 1
        ? (fit === 1 ? text.oneFit : text.oneDidNotFit)
        : fillTemplate(text.fit, { fit: count(fit), total: count(total) });

    return <>
        <HeadlineCard ariaLabel={text.result} label={text.result} value={text.verdict[verdict]} basis={basis} />
        <div className='agenda-stack agenda-stack--tight'>
            <p className='agenda-text'>{untilStop === 0 ? text.untilStopNow : fillTemplate(text.untilStop, { time: formatDuration(untilStop * 60) })}</p>
            <p className='agenda-text'>{timed(text.typicalEnd, typicalEnd)}</p>
            <p className='agenda-text'>{latestTypicalStart === undefined ? text.latestTypicalPassed : timed(text.latestTypical, latestTypicalStart)}</p>
            <p className='agenda-text'>{latestLongestStart === undefined ? text.latestLongestPassed : timed(text.latestLongest, latestLongestStart)}</p>
            {typicalRuns >= 2 && <p className='agenda-text'>{fillTemplate(text.typicalRuns, { count: count(typicalRuns) })}</p>}
            {total < 3 && <p className='agenda-text agenda-secondary'>{text.few}</p>}
        </div>
    </>;
};
