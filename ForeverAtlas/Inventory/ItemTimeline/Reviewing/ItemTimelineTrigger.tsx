// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, MenuItem, TableBody, TableCell, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';
import { CardTable } from '../../../Design/CardTable';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ItemTimelineForItem, type ItemTimelineRow, type ItemTimelineSeries } from './Reviewing';
import { ItemTimelineEvidenceKind } from './ItemTimelineEvidenceKind';
import { ItemTimelineLocation } from './ItemTimelineLocation';
import { itemTimelineText } from './itemTimelineText';

interface ItemTimelineTriggerProps {
    workspaceId: Guid;
    itemId: number;
    label: string;
}

export const ItemTimelineTrigger = ({ workspaceId, itemId, label }: ItemTimelineTriggerProps) => {
    const text = useTranslation(itemTimelineText);
    const [open, setOpen] = useState(false);
    return (
        <>
            <Button size='small' aria-haspopup='dialog' onClick={() => setOpen(true)}>{text.title}</Button>
            {open && <ItemTimelineDialog key={`${workspaceId}:${itemId}`} workspaceId={workspaceId} itemId={itemId} label={label} close={() => setOpen(false)} />}
        </>
    );
};

const seriesKey = (series: ItemTimelineSeries) => JSON.stringify([series.observedCharacterId.toString(), series.location, series.source]);

const ItemTimelineDialog = ({ workspaceId, itemId, label, close }: ItemTimelineTriggerProps & { close: () => void }) => {
    const text = useTranslation(itemTimelineText);
    const format = useMessageFormat();
    const titleId = useId();
    const [selectedKey, setSelectedKey] = useState<string>();
    const [result] = ItemTimelineForItem.use({ workspaceId, itemId });
    const data = result.data[0];
    const timeline = data?.workspaceId?.toString() === workspaceId.toString() && data?.itemId === itemId ? data : undefined;
    const series = timeline?.series ?? [];
    const selected = series.find(entry => seriesKey(entry) === selectedKey) ?? series[0];
    const labelFor = (entry: ItemTimelineSeries) => {
        const named = entry.realm ? format.fill(text.realm, { character: entry.character, realm: entry.realm }) : entry.character;
        return format.fill(text.series, {
            character: entry.alias ? format.fill(text.alias, { character: named, alias: entry.alias }) : named,
            location: text.locations[ItemTimelineLocation[entry.location] as keyof typeof text.locations] ?? text.unknown,
            source: entry.source,
        });
    };
    return (
        <Dialog open onClose={close} aria-labelledby={titleId} fullWidth maxWidth='md'>
            <DialogTitle id={titleId}>{format.fill(text.heading, { item: label })}</DialogTitle>
            <DialogContent dividers>
                {timeline?.isDemo && <Typography variant='body2' role='note' sx={{ mb: 1 }}>{text.demo}</Typography>}
                <QueryState {...result} isEmpty={!selected} emptyMessage={text.empty}>
                    {selected && timeline && (
                        <Box sx={{ display: 'grid', gap: 2 }}>
                            <Typography variant='body2' color='text.secondary'>{format.fill(text.note, { limit: timeline.sampleLimit })}</Typography>
                            <TextField select size='small' id={`${titleId}-series`} label={text.chooseSeries} value={seriesKey(selected)}
                                onChange={event => setSelectedKey(event.target.value)}>
                                {series.map(entry => <MenuItem key={seriesKey(entry)} value={seriesKey(entry)}>{labelFor(entry)}</MenuItem>)}
                            </TextField>
                            <CardTable size='small' aria-label={labelFor(selected)}>
                                <TableHead><TableRow>{text.columns.map(column => <TableCell scope='col' key={column}>{column}</TableCell>)}</TableRow></TableHead>
                                <TableBody>{selected.rows.map(row => <TimelineRow key={new Date(row.at).toISOString()} row={row} />)}</TableBody>
                            </CardTable>
                        </Box>
                    )}
                </QueryState>
            </DialogContent>
            <DialogActions><Button autoFocus onClick={close}>{text.close}</Button></DialogActions>
        </Dialog>
    );
};

const TimelineRow = ({ row }: { row: ItemTimelineRow }) => {
    const text = useTranslation(itemTimelineText);
    const format = useMessageFormat();
    const count = row.conflicting ? text.conflict : row.quantity == null ? text.unknown
        : row.completeness === SectionCompleteness.partial ? format.fill(text.partial, { quantity: row.quantity }) : format.number(row.quantity);
    const changed = row.delta != null && row.delta !== 0;
    const comparison = row.delta == null || !row.comparedWith ? text.noComparison
        : format.fill(changed ? text.change : text.unchanged, {
            at: format.instant(row.comparedWith),
            delta: `${row.delta > 0 ? '+' : ''}${format.number(row.delta)}`,
        });
    return (
        <TableRow>
            <TableCell component='th' scope='row'>{format.instant(row.at)}</TableCell>
            <TableCell>{count}</TableCell>
            <TableCell>{comparison}</TableCell>
            <TableCell>
                {changed && <TimelineEvidence row={row} />}
            </TableCell>
        </TableRow>
    );
};

const TimelineEvidence = ({ row }: { row: ItemTimelineRow }) => {
    const text = useTranslation(itemTimelineText);
    const format = useMessageFormat();
    return (
        <Box>
            <Typography variant='body2' fontWeight={600}>{row.hasPossibleMatch ? text.possible : text.unexplained}</Typography>
            {row.evidence.length > 0 && <Box component='ul' sx={{ m: 0, pl: 2 }}>
                {row.evidence.map((evidence, index) => (
                    <Typography component='li' variant='body2' key={index} fontWeight={evidence.isPossibleMatch ? 600 : undefined}>
                        {format.fill(evidence.quantity == null ? text.evidence : text.evidenceWithQuantity, {
                            kind: text.kinds[ItemTimelineEvidenceKind[evidence.kind] as keyof typeof text.kinds] ?? text.unknownEvidence,
                            at: format.instant(evidence.at),
                            quantity: evidence.quantity ?? '',
                        })}
                    </Typography>
                ))}
            </Box>}
            {row.moreEvidence > 0 && <Typography variant='caption'>{format.fill(text.more, { count: row.moreEvidence })}</Typography>}
        </Box>
    );
};
