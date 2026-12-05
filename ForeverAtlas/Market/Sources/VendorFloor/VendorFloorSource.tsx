// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Money } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { VendorFloorEvidence } from '../../../Economy/Pricing/VendorFloorEvidence';
import { VendorFloorsInWorkspace } from '../../../Inventory/ItemCatalog/VendorFloor/VendorFloor';

export const VendorFloorSource = ({ workspaceId }: { workspaceId: Guid }) => {
    const [result] = VendorFloorsInWorkspace.use({ workspaceId });
    return <>
        <Typography color='text.secondary' sx={{ mb: 1 }}>
            The selected workspace’s imported item catalog supplies NPC sell prices per unit. This source does not supply auction data or record sales.
        </Typography>
        <QueryState {...result} isEmpty={result.hasData && result.data.length === 0} emptyMessage='No vendor sell prices have been observed in this workspace.'>
            {result.data.length > 0 && <TableContainer component={Paper} variant='outlined' sx={{ maxHeight: 360 }}>
                <Table stickyHeader size='small' aria-label='Observed vendor floor prices'>
                    <TableHead><TableRow><TableCell>Item</TableCell><TableCell>Vendor floor per unit</TableCell><TableCell>Evidence</TableCell></TableRow></TableHead>
                    <TableBody>{result.data.map(({ itemName, quote }) => (
                        <TableRow key={quote.itemId}>
                            <TableCell>{itemName} (#{quote.itemId})</TableCell>
                            <TableCell><Money copper={quote.unitCopper} /></TableCell>
                            <TableCell><VendorFloorEvidence quote={quote} /></TableCell>
                        </TableRow>
                    ))}</TableBody>
                </Table>
            </TableContainer>}
        </QueryState>
    </>;
};
