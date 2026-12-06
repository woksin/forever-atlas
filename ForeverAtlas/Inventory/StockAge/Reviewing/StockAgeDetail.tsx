// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { type ReactNode, useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, TableBody, TableCell, TableHead, TableRow, Typography } from '@mui/material';
import { CardTable } from '../../../Design/CardTable';
import { Money } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { StockAgeListingsForItem, type StockAgeRow } from './Reviewing';
import { stockAgeText } from './stockAgeText';

interface StockAgeDetailProps {
    workspaceId: Guid;
    row: StockAgeRow;
    label: string;
    close: () => void;
    renderBands: (itemId: number) => ReactNode;
}

export const StockAgeDetail = ({ workspaceId, row, label, close, renderBands }: StockAgeDetailProps) => {
    const text = useTranslation(stockAgeText);
    const format = useMessageFormat();
    const title = useId();
    const { characterId, itemId } = row;
    const [result] = StockAgeListingsForItem.use({ workspaceId, characterId, itemId });
    const data = result.data[0];
    const listings = data?.workspaceId?.toString() === workspaceId.toString() && data?.characterId?.toString() === characterId.toString() &&
        data?.itemId === itemId ? data.listings : [];
    return <Dialog open onClose={close} aria-labelledby={title} fullWidth maxWidth='md'>
        <DialogTitle id={title}>{format.fill(text.historyTitle, { item: label, character: row.characterName })}</DialogTitle>
        <DialogContent dividers sx={{ display: 'grid', gap: 2 }}>
            <Box>
                <Typography variant='h6' component='h2'>{text.listings}</Typography>
                <Typography variant='body2' color='text.secondary'>{text.listingNote}</Typography>
                <QueryState {...result} isEmpty={!listings.length} emptyMessage={text.noListings}>
                    <CardTable size='small' aria-label={text.listings}>
                        <TableHead><TableRow>{text.listingColumns.map(column => <TableCell scope='col' key={column}>{column}</TableCell>)}</TableRow></TableHead>
                        <TableBody>{listings.map(listing => <TableRow key={listing.auctionId}>
                            <TableCell>{format.instant(listing.firstSeenAt)}</TableCell>
                            <TableCell>{format.instant(listing.lastSeenAt)}</TableCell>
                            <TableCell>{format.number(listing.quantity)}</TableCell>
                            <TableCell><Money copper={listing.buyoutCopper} /></TableCell>
                        </TableRow>)}</TableBody>
                    </CardTable>
                </QueryState>
            </Box>
            <Box>
                <Typography variant='body2' color='text.secondary'>{text.bandNote}</Typography>
                {renderBands(itemId)}
            </Box>
        </DialogContent>
        <DialogActions><Button autoFocus onClick={close}>{text.close}</Button></DialogActions>
    </Dialog>;
};
