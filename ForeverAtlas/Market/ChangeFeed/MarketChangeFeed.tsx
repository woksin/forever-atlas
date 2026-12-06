// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useMemo } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Accordion, AccordionDetails, AccordionSummary, Alert, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { formatRange } from '../../Design/evidence';
import { QueryState } from '../../Design/QueryState';
import { scrollTableSx } from '../../Design/responsive';
import { ItemLabel, useItemNames, type ItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { FixtureChip } from '../MarketChips';
import { useMarketFormat } from '../useMarketFormat';
import { ChangesSinceMarketOpened, type MarketChange, type MarketChangeObservation } from './ChangeFeed';
import { changeFeedText } from './changeFeedText';
import { useMarketVisit } from './useMarketVisit';

const useFeedFormat = () => {
    const text = useTranslation(changeFeedText);
    const { format, price, relative } = useMarketFormat();
    const copper = (value: string) => Number.isSafeInteger(Number(value)) ? price(Number(value)) : `${BigInt(value).toLocaleString(format.locale)}c`;
    return { text, format, copper, relative };
};

const ChangeRow = ({ row, names }: { row: MarketChange; names: ItemNames }) => {
    const { text, format, copper, relative } = useFeedFormat();
    const kind = row.kind as keyof typeof text.kinds;
    const observation = (point: MarketChangeObservation, before: boolean) => {
        const value = kind === 'SourceStale' ? (before ? text.notStale : text.stale)
            : point.value == null ? text.unknown
            : kind === 'AskOutsideRange' ? format.fill(text.minimumAsk, { price: copper(point.value) })
            : format.fill(text.units, { units: BigInt(point.value).toLocaleString(format.locale) });
        return <>
            <Typography variant='body2'>{value}</Typography>
            <Typography variant='caption' color='text.secondary' title={format.dateTime(point.observedAt)}>
                {format.fill(text.observed, { age: relative(point.observedAt) })}
            </Typography>
            {point.snapshotId && <Typography variant='caption' color='text.secondary' display='block' sx={{ overflowWrap: 'anywhere' }}>
                {format.fill(text.snapshot, { id: point.snapshotId })}
            </Typography>}
        </>;
    };
    const evidence = row.range ? format.fill(text.range, {
        range: formatRange(copper(row.range.lowCopper), copper(row.range.highCopper), format.locale),
        samples: row.range.samples, age: relative(row.range.firstObservedAt),
    }) : row.resetReferenceCopper != null ? format.fill(text.reference, { price: copper(row.resetReferenceCopper) })
        : row.staleAfterHours != null ? format.fill(text.staleLimit, { hours: row.staleAfterHours })
        : kind === 'DepthThinned' ? text.depth : text.unknown;
    return <TableRow>
        <TableCell component='th' scope='row'>
            {row.itemId != null && <Typography variant='body2'><ItemLabel itemId={row.itemId} names={names} /></Typography>}
            <Typography variant='body2'>{text.kinds[kind] ?? text.unknown}</Typography>
            <Typography variant='caption' color='text.secondary' title={format.dateTime(row.changedAt)}>{relative(row.changedAt)}</Typography>
        </TableCell>
        <TableCell>{observation(row.before, true)}</TableCell>
        <TableCell>{observation(row.after, false)}</TableCell>
        <TableCell>
            <Typography variant='body2'>{row.source}</Typography>
            <Typography variant='caption' color='text.secondary'>{evidence}</Typography>
        </TableCell>
    </TableRow>;
};

const MarketChanges = ({ workspaceId, marketKey, previousOpen, currentOpen }: {
    workspaceId: Guid; marketKey: string; previousOpen: string; currentOpen: string;
}) => {
    const { text, format } = useFeedFormat();
    const names = useItemNames(workspaceId);
    const [result] = ChangesSinceMarketOpened.use({ workspaceId, marketKey, previousOpen, currentOpen });
    const data = result.data;
    const rows = data?.rows ?? [];
    return <QueryState {...result}>
        <Stack spacing={1}>
            {data?.isUnavailable && <Alert severity='info'>{text.unavailable}</Alert>}
            {data?.from && <Typography variant='body2' color='text.secondary'>{format.fill(text.since, { from: format.instant(data.from) })}</Typography>}
            {data?.isFixture && <FixtureChip />}
            {data?.isLimited && <Alert severity='info'>{text.limited}</Alert>}
            {data && !data.isUnavailable && rows.length === 0 && <Typography role='status' color='text.secondary'>{text.empty}</Typography>}
            {rows.length > 0 && <TableContainer tabIndex={0} aria-label={text.title} sx={{ maxHeight: 480 }}>
                <Table stickyHeader size='small' aria-label={text.title} sx={scrollTableSx}>
                    <TableHead><TableRow>{[text.change, text.before, text.after, text.evidence].map(label =>
                        <TableCell key={label}>{label}</TableCell>)}</TableRow></TableHead>
                    <TableBody>{rows.map(row => <ChangeRow key={`${row.kind}/${row.itemId}/${row.source}/${row.changedAt}`} row={row} names={names} />)}</TableBody>
                </Table>
            </TableContainer>}
        </Stack>
    </QueryState>;
};

export const MarketChangeFeed = ({ workspaceId, marketKey, marketLoading }: { workspaceId: string; marketKey?: string; marketLoading: boolean }) => {
    const id = useId();
    const text = useTranslation(changeFeedText);
    const workspace = useMemo(() => Guid.parse(workspaceId), [workspaceId]);
    const visit = useMarketVisit(workspaceId);
    if (marketLoading && !marketKey) return null;
    return <Accordion defaultExpanded variant='outlined' disableGutters>
        <AccordionSummary id={id} aria-controls={`${id}-details`} expandIcon={<span aria-hidden>⌄</span>}>
            <Typography variant='h2'>{text.title}</Typography>
        </AccordionSummary>
        <AccordionDetails>
            {!visit.previous ? <Typography color='text.secondary'>{text.firstOpen}</Typography>
                : !marketKey ? <Typography color='text.secondary'>{text.noMarket}</Typography>
                : <MarketChanges key={marketKey} workspaceId={workspace} marketKey={marketKey} previousOpen={visit.previous} currentOpen={visit.current} />}
        </AccordionDetails>
    </Accordion>;
};
