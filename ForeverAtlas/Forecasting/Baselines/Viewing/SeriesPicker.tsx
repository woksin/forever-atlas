// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, Button, MenuItem, TextField, Typography } from '@mui/material';
import { ForecastSeries } from './Viewing';
import { ForecastSeriesPage, SearchSeries } from './ViewingClient';
import { forecastingText } from '../../forecastingText';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';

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
            <TextField select size='small' label={common.series} value={chosen ? seriesKey(chosen) : ''} helperText={common.seriesHelp} sx={{ minWidth: 260 }}
                onChange={event => select(event.target.value)}>
                {options.map(series => <MenuItem key={seriesKey(series)} value={seriesKey(series)}>{fill(common.seriesOption, { item: series.itemName, market: series.marketName })}{series.isFixture ? common.fixtureSuffix : ''}</MenuItem>)}
            </TextField>
        )}
        {current && series.length === 0 && <Typography role='status' color='text.secondary'>{current.term ? common.noMatches : common.noSeries}</Typography>}
    </>;
};

export const SeriesPicker = ({ chosen, onChoose }: SeriesChoiceProps) => {
    const { common } = useTranslation(forecastingText);
    const { fill } = useMessageFormat();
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

    const [query] = SearchSeries.use({ term, page });
    const waitingForTerm = input.trim() !== term;
    const current = !waitingForTerm && query.data?.term === term && query.data?.page === page ? query.data : undefined;

    return <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
        <TextField size='small' label={common.searchSeries} value={input} onChange={event => setInput(event.target.value)} slotProps={{ htmlInput: { maxLength: 80 } }} />
        <QueryState isPerforming={query.isPerforming || waitingForTerm} hasData={!!current} isAuthorized={query.isAuthorized} isSuccess={query.isSuccess}>
            <SeriesOptions current={current} chosen={chosen} onChoose={onChoose} />
        </QueryState>
        {(page > 0 || current?.hasNext) && (
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                <Button size='small' disabled={page === 0 || waitingForTerm} onClick={() => setPage(page - 1)}>{common.previousPage}</Button>
                <Typography variant='caption' aria-live='polite'>{fill(common.page, { page: page + 1 })}</Typography>
                <Button size='small' disabled={!current?.hasNext} onClick={() => setPage(page + 1)}>{common.nextPage}</Button>
            </Box>
        )}
    </Box>;
};
