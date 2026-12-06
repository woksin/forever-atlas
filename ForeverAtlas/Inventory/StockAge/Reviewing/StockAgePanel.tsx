// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { type ReactNode, useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Accordion, AccordionDetails, AccordionSummary, Box, Button, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { CardTable } from '../../../Design/CardTable';
import { KnowledgeChip, Money } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ItemLabel, itemName, useItemNames } from '../../ItemCatalog/Listing/ItemLabel';
import { useInventoryLabels } from '../../useInventoryLabels';
import { StockAgeForWorkspace, type StockAgeRow } from './Reviewing';
import { StockAgeDetail } from './StockAgeDetail';
import { stockAgeText } from './stockAgeText';

const pageSize = 50;

interface StockAgePanelProps {
    workspaceId: Guid;
    renderBands: (itemId: number) => ReactNode;
}

const AgeEvidence = ({ row }: { row: StockAgeRow }) => {
    const text = useTranslation(stockAgeText);
    const format = useMessageFormat();
    const hours = row.unchangedHours;
    const age = hours == null ? text.unknownAge : hours === 0 ? text.underHour : hours < 24
        ? format.fill(text.hours, { count: hours }) : format.fill(text.days, { count: Math.floor(hours / 24) });
    return <>
        <Typography variant='body2'>{age}</Typography>
        <Box sx={{ display: 'flex', alignItems: 'center', flexWrap: 'wrap', gap: 0.5 }}>
            <KnowledgeChip knowledge={row.knowledge} />
            {row.isPartial && <Typography variant='caption'>{text.partial}</Typography>}
        </Box>
        <Typography variant='caption' color='text.secondary' component='div'>
            {row.source || text.unknownSource} · {row.observedAt ? format.instant(row.observedAt) : text.unknownDate}
        </Typography>
    </>;
};

const StockEstimate = ({ row }: { row: StockAgeRow }) => {
    const text = useTranslation(stockAgeText);
    const format = useMessageFormat();
    const value = row.estimate;
    return <>
        <Money copper={value?.totalCopper} />
        {value && <>
            <Typography component='div' variant='caption' color='text.secondary'>
                {format.parts(text.valuation, { quantity: format.number(value.pricedQuantity), unit: <Money copper={value.unitCopper} /> })}
            </Typography>
            <Typography component='div' variant='caption' color='text.secondary'>
                {format.fill(text.priceEvidence, { market: value.market, provider: value.provider, at: format.instant(value.observedAt) })}
            </Typography>
        </>}
    </>;
};

const StockAgeView = ({ workspaceId, renderBands }: StockAgePanelProps) => {
    const text = useTranslation(stockAgeText);
    const { format, qty, locationLabel } = useInventoryLabels();
    const [offset, setOffset] = useState(0);
    const [selected, select] = useState<StockAgeRow>();
    const [result] = StockAgeForWorkspace.use({ workspaceId, offset });
    const data = result.data[0];
    const page = data?.workspaceId?.toString() === workspaceId.toString() ? data : undefined;
    const names = useItemNames(page?.isDemo ? undefined : workspaceId);
    const picked = selected && page?.rows.find(row => row.itemId === selected.itemId && row.location === selected.location &&
        row.characterId.toString() === selected.characterId.toString());
    return <Box sx={{ display: 'grid', gap: 1.5 }}>
        <Typography variant='body2' color='text.secondary'>{text.note}</Typography>
        <Typography variant='body2' color='text.secondary'>{page?.isDemo ? text.demo : text.estimateNote}</Typography>
        <QueryState {...result} isEmpty={!page?.rows.length} emptyMessage={text.empty}>
            {page && <>
                <TableContainer>
                    <CardTable size='small' aria-label={text.title}>
                        <TableHead><TableRow>{text.columns.map(column => <TableCell scope='col' key={column}>{column}</TableCell>)}</TableRow></TableHead>
                        <TableBody>{page.rows.map(row => {
                            const label = <ItemLabel itemId={row.itemId} names={names} fallback={row.itemName ?? undefined} />;
                            const location = locationLabel(row.location);
                            const name = itemName(row.itemId, names, row.itemName ?? undefined);
                            return <TableRow key={`${row.characterId.toString()}:${row.location}:${row.itemId}`} hover>
                                <TableCell component='th' scope='row'>
                                    {page.isDemo ? label : <Button size='small' onClick={() => select(row)} aria-haspopup='dialog'
                                        aria-label={format.fill(text.inspect, { item: name, character: row.characterName, location })}
                                        sx={{ minWidth: 0, p: 0, textTransform: 'none', textAlign: 'left', justifyContent: 'flex-start' }}>{label}</Button>}
                                </TableCell>
                                <TableCell>{row.characterName} · {location}</TableCell>
                                <TableCell>{row.isPartial ? format.fill(text.atLeast, { count: qty(row.quantity) }) : qty(row.quantity)}</TableCell>
                                <TableCell><AgeEvidence row={row} /></TableCell>
                                <TableCell><StockEstimate row={row} /></TableCell>
                            </TableRow>;
                        })}</TableBody>
                    </CardTable>
                </TableContainer>
                <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' }}>
                    <Typography variant='body2' role='status' color='text.secondary'>
                        {format.fill(text.showing, { from: page.offset + 1, to: page.offset + page.rows.length, total: page.total })}
                    </Typography>
                    <Button size='small' disabled={result.isPerforming || page.offset === 0}
                        onClick={() => setOffset(Math.max(0, page.offset - pageSize))}>{text.previous}</Button>
                    <Button size='small' disabled={result.isPerforming || page.offset + page.rows.length >= page.total}
                        onClick={() => setOffset(page.offset + pageSize)}>{text.next}</Button>
                </Box>
            </>}
        </QueryState>
        {picked && !page?.isDemo && <StockAgeDetail workspaceId={workspaceId} row={picked}
            label={itemName(picked.itemId, names, picked.itemName ?? undefined)} close={() => select(undefined)} renderBands={renderBands} />}
    </Box>;
};

export const StockAgePanel = (props: StockAgePanelProps) => {
    const text = useTranslation(stockAgeText);
    const summary = useId();
    const details = useId();
    const [expanded, setExpanded] = useState(false);
    return <Accordion variant='outlined' disableGutters expanded={expanded} onChange={(_, open) => setExpanded(open)}>
        <AccordionSummary id={summary} aria-controls={details} expandIcon={<span aria-hidden>⌄</span>}>
            <Typography component='span' variant='h6'>{text.title}</Typography>
        </AccordionSummary>
        <AccordionDetails>{expanded && <StockAgeView {...props} />}</AccordionDetails>
    </Accordion>;
};
