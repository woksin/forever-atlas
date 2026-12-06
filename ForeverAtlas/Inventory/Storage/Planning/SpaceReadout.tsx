// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { formatCopper } from '../../../Design/format';
import { KnowledgeChip, observedLabel } from '../../../Design/Planning';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { SpaceAction, SpacePlan, SpaceReading } from './Planning';
import { spacePlanText } from './spacePlanText';

const SpaceRows = ({ reading, section }: { reading: SpaceReading; section: 'bags' | 'bank' }) => {
    const text = useTranslation(spacePlanText);
    const format = useMessageFormat();
    const families: Readonly<Record<string, string>> = text.families;
    const sources: Readonly<Record<string, string>> = text.sources;
    return <Box sx={{ flex: '1 1 290px', minWidth: 0 }}>
        <Typography variant='subtitle2' component='h4'>{text.headings[section]}</Typography>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
            <KnowledgeChip knowledge={reading.knowledge} />
            <Typography variant='caption'>{observedLabel(reading.observedAt ?? undefined, format.locale)}</Typography>
            {reading.source && <Typography variant='caption'>{sources[reading.source] ?? reading.source}</Typography>}
        </Box>
        <TableContainer>
            <Table size='small' aria-label={text.headings[section]}>
                <TableHead><TableRow>
                    <TableCell>{text.family}</TableCell><TableCell align='right'>{text.free}</TableCell><TableCell align='right'>{text.total}</TableCell>
                </TableRow></TableHead>
                <TableBody>{reading.families.map(row => <TableRow key={row.family}>
                    <TableCell component='th' scope='row'>
                        {families[row.family] ?? text.unknown}
                        {row.isPartial && <Typography variant='caption' display='block'>{text.partial}</Typography>}
                    </TableCell>
                    <TableCell align='right'>{row.free == null ? text.unknown : format.number(row.free)}</TableCell>
                    <TableCell align='right'>{row.total == null ? text.unknown : format.number(row.total)}</TableCell>
                </TableRow>)}</TableBody>
            </Table>
        </TableContainer>
    </Box>;
};

const ActionRow = ({ action }: { action: SpaceAction }) => {
    const text = useTranslation(spacePlanText);
    const format = useMessageFormat();
    const kinds: Readonly<Record<string, string>> = text.kinds;
    const sources: Readonly<Record<string, string>> = text.sources;
    return <Box component='li' sx={{ mb: 1 }}>
        <Typography variant='subtitle2'>
            {kinds[action.kind] ?? text.unknown}: {action.itemName ?? format.fill(text.item, { id: action.itemId })}
        </Typography>
        <Typography variant='body2'>{format.fill(text.impact, { quantity: action.quantity, count: action.slots })}</Typography>
        {action.destination && <Typography variant='body2'>{format.fill(text.dest, { name: action.destination })}</Typography>}
        {['junk', 'vendor', 'post'].includes(action.kind) && <Typography variant='body2'>
            {format.fill(action.kind === 'post' ? text.auctionValue : text.vendorValue, {
                value: action.valueCopper == null ? text.unknown : formatCopper(action.valueCopper, format.locale),
            })}
        </Typography>}
        {action.valueObservedAt && <Typography variant='caption' color='text.secondary'>
            {format.fill(text.priceEvidence, { source: action.valueSource ? sources[action.valueSource] ?? action.valueSource : text.unknown,
                time: format.instant(action.valueObservedAt) })}
        </Typography>}
    </Box>;
};

export const SpaceReadout = ({ plan }: { plan: SpacePlan }) => {
    const text = useTranslation(spacePlanText);
    const format = useMessageFormat();
    return <>
        <Typography variant='h6' component='h3'>{text.capacity}</Typography>
        <Box sx={{ display: 'flex', gap: 2, flexWrap: 'wrap' }}>
            <SpaceRows reading={plan.bags} section='bags' />
            <SpaceRows reading={plan.bank} section='bank' />
        </Box>
        <Typography variant='h6' component='h3'>{text.actions}</Typography>
        <Typography variant='body2' color='text.secondary'>
            {format.fill(text.itemsObserved, { time: plan.itemsObservedAt ? format.instant(plan.itemsObservedAt) : text.unknown })}
        </Typography>
        {plan.actions.length === 0 ? <Typography role='status' variant='body2'>
            {plan.hasCurrentItems ? text.noActions : text.noCurrentItems}
        </Typography> : <Box component='ol' sx={{ pl: 3, my: 0 }}>
            {plan.actions.map(action => <ActionRow key={`${action.kind}-${action.itemId}-${action.valueSource}-${action.valueObservedAt}`} action={action} />)}
        </Box>}
    </>;
};
