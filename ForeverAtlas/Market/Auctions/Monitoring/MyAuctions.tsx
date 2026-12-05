// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { scrollTableSx } from '../../../Design/responsive';
import { useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { AuctionsInWorkspace } from './Monitoring';
import { OwnAuctionRow } from './OwnAuctionRow';
import { RelistExport } from './RelistExport';
import { defaultCopperStep } from './relistPrice';
import { useAuctionLabels } from './useAuctionLabels';
import { useRelistStep } from './useRelistStep';

export const MyAuctions = ({ workspaceId }: { workspaceId: string }) => {
    const { text, format } = useAuctionLabels();
    const [result] = AuctionsInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const { draft, step, changeStep, saveFailed } = useRelistStep(workspaceId);
    const rows = result.data;
    const names = useItemNames(Guid.parse(workspaceId));

    return (
        <Stack component='section' spacing={1.5} aria-labelledby='my-auctions-title'>
            <Typography id='my-auctions-title' variant='h6' component='h2'>{text.page.title}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.page.note}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.page.comparisonNote}</Typography>
            <TextField
                size='small'
                label={text.page.offset}
                value={draft}
                onChange={event => changeStep(event.target.value)}
                error={step === undefined}
                helperText={step === undefined ? text.page.offsetInvalid : format.fill(text.page.offsetHint, { default: defaultCopperStep })}
                slotProps={{ htmlInput: { inputMode: 'numeric' } }}
                sx={{ alignSelf: 'start', width: { xs: '100%', sm: 'auto' } }}
            />
            {saveFailed && <Typography variant='body2' role='status'>{text.page.saveFailed}</Typography>}
            <QueryState {...result} isEmpty={!rows.length} emptyMessage={text.page.empty}>
                <TableContainer>
                    <Table size='small' aria-label={text.page.tableLabel} sx={scrollTableSx}>
                        <TableHead>
                            <TableRow>
                                <TableCell>{text.page.headings.listing}</TableCell>
                                <TableCell align='right'>{text.page.headings.ownBuyout}</TableCell>
                                <TableCell>{text.page.headings.minimumAsk}</TableCell>
                                <TableCell>{text.page.headings.comparison}</TableCell>
                                <TableCell align='right'>{text.page.headings.suggested}</TableCell>
                                <TableCell>{text.page.headings.expiry}</TableCell>
                            </TableRow>
                        </TableHead>
                        <TableBody>{rows.map(row => <OwnAuctionRow key={row.listing.key} row={row} step={step} names={names} />)}</TableBody>
                    </Table>
                </TableContainer>
                <RelistExport rows={rows} step={step} />
            </QueryState>
        </Stack>
    );
};
