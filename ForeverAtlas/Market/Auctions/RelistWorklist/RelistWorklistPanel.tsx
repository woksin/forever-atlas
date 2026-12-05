// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { scrollTableSx } from '../../../Design/responsive';
import type { ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useAuctionLabels } from '../Monitoring/useAuctionLabels';
import { RelistWorklistInWorkspace } from './RelistWorklist';
import { RelistWorklistRow } from './RelistWorklistRow';
import { worklistText } from './worklistText';

export const RelistWorklistPanel = ({ workspaceId, names }: { workspaceId: Guid; names: ItemNames }) => {
    const titleId = useId();
    const text = useTranslation(worklistText);
    const { text: auctions, format } = useAuctionLabels();
    const [result] = RelistWorklistInWorkspace.use({ workspaceId });
    const data = result.data;
    const rows = data?.rows ?? [];
    const headings = auctions.page.headings;

    return <Stack component='section' spacing={1} aria-labelledby={titleId} sx={{ minWidth: 0 }}>
        <Typography id={titleId} variant='h6' component='h2'>{text.title}</Typography>
        <QueryState {...result} isEmpty={!rows.length} emptyMessage={text.empty}>
            {data && rows.length > 0 && <>
                <Typography variant='body2' color='text.secondary'>
                    {format.fill(text.scope, { hours: data.endingSoonHours })}
                </Typography>
                <Typography variant='body2' color='text.secondary'>{text.ranking}</Typography>
                <Typography variant='body2' color='text.secondary'>
                    {format.fill(text.history, { days: data.sellThroughWindowDays, minimum: data.minimumOutcomes })}
                </Typography>
                <TableContainer tabIndex={0} role='region' aria-labelledby={titleId}>
                    <Table size='small' aria-labelledby={titleId} sx={scrollTableSx}>
                        <TableHead><TableRow>
                            <TableCell scope='col'>{headings.listing}</TableCell>
                            <TableCell scope='col'>{text.review}</TableCell>
                            <TableCell scope='col' align='right'>{headings.ownBuyout}</TableCell>
                            <TableCell scope='col'>{headings.minimumAsk}</TableCell>
                            <TableCell scope='col' align='right'>{text.value}</TableCell>
                            <TableCell scope='col'>{text.sellThrough}</TableCell>
                        </TableRow></TableHead>
                        <TableBody>{rows.map(row => <RelistWorklistRow key={row.listing.key} row={row} names={names} />)}</TableBody>
                    </Table>
                </TableContainer>
            </>}
        </QueryState>
    </Stack>;
};
