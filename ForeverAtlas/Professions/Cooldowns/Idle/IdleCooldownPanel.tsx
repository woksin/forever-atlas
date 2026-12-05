// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { PriceHistoryLabel } from '../../../Economy/Pricing/PriceHistoryLabel';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { useNow } from '../../../Agenda/useNow';
import { formatRange } from '../../../Design/evidence';
import { formatCopper, formatRelative } from '../../../Design/format';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { scrollTableSx } from '../../../Design/responsive';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { type MarketOption } from '../../../Market/MarketOption';
import { IdleCooldownRow, IdleCooldownsForWorkspace, IdleCraftValue } from './Idle';
import { idleCooldownText } from './idleCooldownText';

const useValueLabel = () => {
    const text = useTranslation(idleCooldownText);
    const format = useMessageFormat();
    return ({ minimumCopper, maximumCopper }: IdleCraftValue): string => {
        const low = minimumCopper == null ? null : formatCopper(minimumCopper, format.locale);
        const high = maximumCopper == null ? null : formatCopper(maximumCopper, format.locale);
        if (low !== null && high !== null) return formatRange(low, high, format.locale);
        if (low !== null) return format.fill(text.minimum, { amount: low });
        if (high !== null) return format.fill(text.maximum, { amount: high });
        return text.unknown;
    };
};

const ValueEvidence = ({ value, now }: { value?: IdleCraftValue | null; now: Date }) => {
    const text = useTranslation(idleCooldownText);
    const format = useMessageFormat();
    const valueLabel = useValueLabel();
    if (value == null) return text.unknown;

    return <>
        {valueLabel(value)}
        <Typography variant='caption' color='text.secondary' display='block'>
            {format.fill(text.source, {
                basis: value.isAuction ? text.reference : text.floor,
                source: value.source,
                age: formatRelative(value.observedAt, now, format.locale),
            })}
        </Typography>
        <PriceHistoryLabel depth={value.historyDepth} />
        {value.isAuction && !value.historyDepth && <Typography variant='caption' color='text.secondary' display='block'>
            {value.sampleCount == null ? text.samplesUnknown : format.fill(text.samples, { count: value.sampleCount })}
        </Typography>}
    </>;
};

const IdleCooldownTable = ({ rows, now }: { rows: IdleCooldownRow[]; now: Date }) => {
    const text = useTranslation(idleCooldownText);
    const format = useMessageFormat();
    const headings = [text.character, text.recipe, text.readySince, text.estimatedMissed, text.value];
    return (
        <TableContainer component={Paper} variant='outlined'>
            <Table size='small' aria-label={text.title} sx={scrollTableSx}>
                <TableHead><TableRow>{headings.map(heading => <TableCell key={heading}>{heading}</TableCell>)}</TableRow></TableHead>
                <TableBody>
                    {rows.map(row => <TableRow key={String(row.timerId)}>
                        <TableCell>{row.characterName}</TableCell>
                        <TableCell>{row.label}</TableCell>
                        <TableCell>
                            {formatRelative(row.readySince, now, format.locale)} · {row.isInferredReady ? text.inferred : text.confirmed}
                            <Typography variant='caption' color='text.secondary' display='block'>
                                {format.fill(text.observed, { age: formatRelative(row.recordedAt, now, format.locale) })}
                            </Typography>
                        </TableCell>
                        <TableCell>{text.durationUnknown}</TableCell>
                        <TableCell><ValueEvidence value={row.valuePerCraft} now={now} /></TableCell>
                    </TableRow>)}
                </TableBody>
            </Table>
        </TableContainer>
    );
};

interface IdleCooldownPanelProps {
    workspaceId: Guid;
    market?: MarketOption;
    revision: string;
}

const IdleCooldownView = ({ workspaceId, market, revision }: IdleCooldownPanelProps) => {
    const text = useTranslation(idleCooldownText);
    const format = useMessageFormat();
    const now = useNow(60_000);
    const args = { workspaceId, marketKey: market?.key };
    const [result, refresh] = IdleCooldownsForWorkspace.use(args);
    useRefreshOn(`${now.getTime()}:${revision}`, () => { refresh(args); });
    const data = result.hasData ? result.data : undefined;
    return (
        <Panel title={text.title}>
            <QueryState {...result}>
                {data && <>
                    {data.rows.length === 0 ? <Typography color='text.secondary'>{text.empty}</Typography> : <>
                        <Typography variant='body2' color='text.secondary'>{text.explanation}</Typography>
                        <IdleCooldownTable rows={data.rows} now={now} />
                        <Typography variant='caption' color='text.secondary'>
                            {text.valueNote}{market && ` ${format.fill(text.marketNote, { market: market.label })}`}
                        </Typography>
                    </>}
                    <Typography variant='caption' color='text.secondary'>{format.fill(text.excluded, { count: data.charactersWithoutKnownTimers })}</Typography>
                </>}
            </QueryState>
        </Panel>
    );
};

export const IdleCooldownPanel = ({ isDemo, market, ...props }: IdleCooldownPanelProps & { isDemo: boolean }) => {
    if (isDemo) return null;
    const realMarket = market?.isFixture ? undefined : market;
    return <IdleCooldownView key={realMarket?.key ?? ''} market={realMarket} {...props} />;
};
