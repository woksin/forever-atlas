// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { auctionAssumptionText } from '../Assumptions/auctionAssumptionText';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Box, Chip, Paper, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { CardTable } from '../../../Design/CardTable';
import { formatCopper, formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { RowWindowFooter, useRowWindow } from '../../../Design/RowWindow';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { useAccountRevision } from '../../../Inventory/Holdings/useAccountRevision';
import { isItemIdLabel } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { VendorCapturesForStock, type CapturedStackValue } from './VendorCaptures';
import { vendorCaptureText } from './vendorCaptureText';

const StackValues = ({ row, now }: { row: CapturedStackValue; now: Date }) => {
    const text = useTranslation(vendorCaptureText);
    const format = useMessageFormat();
    const copper = (value: number | null | undefined) => value == null ? text.unknown
        : `${value < 0 ? '−' : ''}${formatCopper(Math.abs(value), format.locale)}`;
    const age = (at: Date | string | null | undefined) => at ? formatRelative(at, now, format.locale) : text.unknown;
    const item = isItemIdLabel(row.itemId, row.itemName)
        ? format.fill(text.itemId, { id: row.itemId }) : `${row.itemName} (#${row.itemId})`;
    return <TableRow>
        <TableCell component='th' scope='row'>{item}</TableCell>
        <TableCell>{format.fill(text.holding, { character: row.characterName, location: row.location === 'bags' ? text.bags : text.bank, count: row.quantity })}
            {row.isBound && <Typography variant='caption' display='block'>{text.bound}</Typography>}
            {row.hasClaims && <Typography variant='caption' display='block'>{text.claims}</Typography>}
        </TableCell>
        <TableCell>{row.vendorUnitCopper == null ? text.unknown : format.fill(text.vendorAmount, { unit: copper(row.vendorUnitCopper), stack: copper(row.vendorStackCopper) })}
            <Typography variant='caption' display='block'>{age(row.observedAt)}{row.knowledge === 'stale' && ` · ${text.stale}`}</Typography>
        </TableCell>
        <TableCell>{row.auctionUnitCopper == null ? text.unknown : format.fill(text.auctionAmount, { unit: copper(row.auctionUnitCopper), net: copper(row.auctionNetCopper) })}
            {row.auctionUnitCopper != null && <Typography variant='caption' display='block'>{age(row.auctionObservedAt)}</Typography>}
            {row.vendorBeatsNet && <Chip variant='outlined' size='small' label={text.beatsNet} />}
        </TableCell>
    </TableRow>;
};

/** One comparison for owned stacks. Market Deals still treats its separate auction flip candidates as purchases. */
export const VendorCapturePanel = ({ workspaceId, itemId, marketKey }: { workspaceId: Guid; itemId?: number; marketKey?: string }) => {
    const { label: feeAssumption } = useTranslation(auctionAssumptionText);
    const text = useTranslation(vendorCaptureText);
    const format = useMessageFormat();
    const args = { workspaceId, itemId, marketKey };
    const [result, refresh] = VendorCapturesForStock.use(args);
    const { revision } = useAccountRevision(workspaceId);
    useRefreshOn(revision, () => refresh(args));
    const report = result.data;
    const rows = useRowWindow(report?.rows ?? []);
    const now = new Date();
    return <Box component='section' sx={{ display: 'grid', gap: 1 }}>
        <Typography variant='h6' component='h3'>{text.title}</Typography>
        <Typography variant='body2' color='text.secondary'>{text.notice}</Typography>
        <Typography variant='caption'>{feeAssumption}</Typography>
        <QueryState {...result} isEmpty={result.hasData && report?.totalStacks === 0} emptyMessage={text.empty}>
            {report && report.totalStacks > 0 && <>
                <Typography variant='body2'>{format.fill(text.coverage, { stacks: report.unknownStacks, units: report.unknownUnits, total: report.totalStacks })}</Typography>
                <TableContainer component={Paper} variant='outlined'>
                    <CardTable size='small' aria-label={text.title}>
                        <TableHead><TableRow>{text.headings.map(label => <TableCell key={label}>{label}</TableCell>)}</TableRow></TableHead>
                        <TableBody>{rows.shown.map(row => <StackValues key={`${row.characterId}:${row.location}:${row.stackNumber}`} row={row} now={now} />)}</TableBody>
                    </CardTable>
                </TableContainer>
                <RowWindowFooter rows={rows} />
                {report.rows.length < report.totalStacks && <Typography variant='caption'>{format.fill(text.limited, { count: report.rows.length })}</Typography>}
            </>}
        </QueryState>
    </Box>;
};
