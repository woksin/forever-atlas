// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { AuctionsInWorkspace } from './Monitoring';
import { OwnAuctionRow } from './OwnAuctionRow';
import { RelistExport } from './RelistExport';
import { defaultCopperStep } from './relistPrice';
import { useRelistStep } from './useRelistStep';

export const MyAuctions = ({ workspaceId }: { workspaceId: string }) => {
    const [result] = AuctionsInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const { draft, step, changeStep, saveFailed } = useRelistStep(workspaceId);
    const rows = result.data;
    const names = useItemNames(Guid.parse(workspaceId));

    return (
        <Stack component='section' spacing={1.5} aria-labelledby='my-auctions-title'>
            <Typography id='my-auctions-title' variant='h6' component='h2'>My auctions</Typography>
            <Typography variant='body2' color='text.secondary'>
                Listings are from your last addon import, excluding known expiries that have passed. A listing may already have sold or been cancelled.
                Each listing uses its own house’s snapshot, matched by the character’s region, ruleset and faction.
                The minimum ask could be your own listing. These snapshots do not identify sellers.
            </Typography>
            <Typography variant='body2' color='text.secondary'>
                Comparisons require a real ask and your listing to have been observed in the last four hours. Inferred asks are shown for context only.
            </Typography>
            <TextField
                size='small'
                label='Relist offset (copper per unit)'
                value={draft}
                onChange={event => changeStep(event.target.value)}
                error={step === undefined}
                helperText={step === undefined ? 'Enter a positive whole number of copper.' :
                    `Amount below the minimum ask, with a 1 copper floor. Your browser setting (default ${defaultCopperStep}), not a market fact.`}
                slotProps={{ htmlInput: { inputMode: 'numeric' } }}
                sx={{ alignSelf: 'start' }}
            />
            {saveFailed && <Typography variant='body2' role='status'>This browser could not save the setting.</Typography>}
            <QueryState {...result} isEmpty={!rows.length} emptyMessage='No potentially active listings in the retained imports. Open your own auctions in game and import a new addon snapshot to check.'>
                <TableContainer>
                    <Table size='small' aria-label='Last-seen own auctions and market asks'>
                        <TableHead>
                            <TableRow>
                                <TableCell>Listing</TableCell>
                                <TableCell align='right'>Own unit buyout</TableCell>
                                <TableCell>Latest minimum unit ask</TableCell>
                                <TableCell>Comparison</TableCell>
                                <TableCell align='right'>Suggested relist per unit</TableCell>
                                <TableCell>Expiry</TableCell>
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
