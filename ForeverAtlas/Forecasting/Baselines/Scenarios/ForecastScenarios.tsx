// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Message } from '@cratis/components/Display';
import { formatInstant } from '../../../Content/labels';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { formatCopper } from '../../../Design/format';
import type { ForecastEventAdjustment } from '../Viewing/Viewing';
import { scenarioText } from '../../scenarioText';
import { useForecastLabels } from '../../useForecastLabels';
import { ForecastScenarioView } from './Scenarios';
import './ForecastScenarios.css';

export const ForecastScenarios = ({ adjustment, scenarios }: { adjustment?: ForecastEventAdjustment; scenarios?: ForecastScenarioView }) => {
    const text = useTranslation(scenarioText);
    const format = useMessageFormat();
    const { percent } = useForecastLabels();
    const money = (copper: number) => formatCopper(copper, format.locale);
    const analog = scenarios?.analog;
    const calendar = scenarios?.calendar ?? [];
    return (
        <div className='forecast-scenarios'>
            {adjustment && <div role='alert'><Message severity='info' live={false}>
                <span className='forecast-scenarios__text'>{adjustment.applied ? text.applied : text.notApplied}</span>
                <span className='forecast-scenarios__text'>{format.fill(text.eventBand, {
                    low: money(adjustment.range.q10), high: money(adjustment.range.q90),
                    events: adjustment.events.map(event => [event.label, formatInstant(event.effectiveAt)].filter(Boolean).join(' · ')).join(', '),
                })}</span>
                <span className='forecast-scenarios__caption'>{format.fill(text.evidence, {
                    cutoffs: adjustment.evaluated, events: adjustment.historicalEvents,
                    adjusted: percent(adjustment.adjustedRelativeError), control: percent(adjustment.controlRelativeError),
                    adjustedCoverage: percent(adjustment.adjustedCoverage), controlCoverage: percent(adjustment.controlCoverage),
                })}</span>
            </Message></div>}
            {scenarios?.isColdStart && <div role='alert'><Message severity='warn' live={false}>
                <span className='forecast-scenarios__text'>{text.analog}</span>
                {analog ? format.fill(text.analogRange, { low: percent(analog.lowReturn), high: percent(analog.highReturn),
                    itemClass: analog.classId, subclass: analog.subclassId, from: analog.itemLevelFrom, to: analog.itemLevelTo, peers: analog.peers.join(', ') })
                    : text.noAnalogs}
            </Message></div>}
            {calendar.length > 0 && <div role='alert'><Message severity='info' live={false}>
                <span className='forecast-scenarios__text'>{text.calendar}</span>
                <span role='list' className='forecast-scenarios__list'>
                    {calendar.map(row => <span role='listitem' key={`${row.kind}:${row.label}:${row.at}`} className='forecast-scenarios__text'>
                        {format.fill(text.calendarRange, { event: row.kind === 'daily' ? text.daily : row.kind === 'weekly' ? text.weekly : row.label,
                            time: formatInstant(row.at), low: money(row.lowCopper), high: money(row.highCopper) })}
                    </span>)}
                </span>
            </Message></div>}
        </div>
    );
};
