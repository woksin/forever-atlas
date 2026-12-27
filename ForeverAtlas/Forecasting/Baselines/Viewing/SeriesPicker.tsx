// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, TextInput } from '@cratis/components/Common';
import { SearchSeries, type ForecastSeries, type ForecastSeriesPage } from './Viewing';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { forecastingText } from '../../forecastingText';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import './SeriesPicker.css';

const seriesKey = (series: ForecastSeries) => `${series.market}|${series.item}`;

interface SeriesChoiceProps {
    chosen?: ForecastSeries;
    onChoose: (series: ForecastSeries) => void;
}

const SeriesOptions = ({ current, chosen, onChoose }: SeriesChoiceProps & { current?: ForecastSeriesPage }) => {
    const { common } = useTranslation(forecastingText);
    const { fill } = useMessageFormat();
    const series = current?.series ?? [];
    const options = chosen && !series.some(candidate => seriesKey(candidate) === seriesKey(chosen)) ? [chosen, ...series] : series;
    const select = (key: string) => {
        const selection = options.find(candidate => seriesKey(candidate) === key);
        if (selection) onChoose(selection);
    };

    return <>
        {options.length > 0 && (
            <LabeledDropdown label={common.series} value={chosen ? seriesKey(chosen) : ''} onChange={select} help={common.seriesHelp} className='series-picker__select' width='260px'
                options={options.map(series => ({ value: seriesKey(series), label: `${fill(common.seriesOption, { item: series.itemName, market: series.marketName })}${series.isFixture ? common.fixtureSuffix : ''}` }))} />
        )}
        {current && series.length === 0 && <p role='status' className='series-picker__status'>{current.term ? common.noMatches : common.noSeries}</p>}
    </>;
};

export const SeriesPicker = ({ chosen, onChoose }: SeriesChoiceProps) => {
    const { common } = useTranslation(forecastingText);
    const { fill } = useMessageFormat();
    const searchId = useId();
    const [input, setInput] = useState('');
    const [term, setTerm] = useState('');
    const [page, setPage] = useState(0);
    useEffect(() => {
        const timer = window.setTimeout(() => {
            setTerm(input.trim());
            setPage(0);
        }, 250);
        return () => window.clearTimeout(timer);
    }, [input]);

    const [query] = SearchSeries.use({ term, pageIndex: page });
    const waitingForTerm = input.trim() !== term;
    const current = !waitingForTerm && query.data?.term === term && query.data?.page === page ? query.data : undefined;

    return <div className='series-picker'>
        <div className='series-picker__field'>
            <label htmlFor={searchId}>{common.searchSeries}</label>
            <TextInput id={searchId} value={input} onChange={setInput} maxLength={80} />
        </div>
        <QueryState isReady={query.isReady} isPerforming={query.isPerforming || waitingForTerm} hasData={!!current} isAuthorized={query.isAuthorized} isSuccess={query.isSuccess}>
            <SeriesOptions current={current} chosen={chosen} onChoose={onChoose} />
        </QueryState>
        {(page > 0 || current?.hasNext) && (
            <div className='series-picker__paging'>
                <Button type='button' variant='ghost' size='small' disabled={page === 0 || waitingForTerm} onClick={() => setPage(page - 1)}>{common.previousPage}</Button>
                <span className='series-picker__page' aria-live='polite'>{fill(common.page, { page: page + 1 })}</span>
                <Button type='button' variant='ghost' size='small' disabled={!current?.hasNext} onClick={() => setPage(page + 1)}>{common.nextPage}</Button>
            </div>
        )}
    </div>;
};
