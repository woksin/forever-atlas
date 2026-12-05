// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { scrollTableSx } from '../../../Design/responsive';
import { Money } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { VendorFloorEvidence } from '../../../Economy/Pricing/VendorFloorEvidence';
import { useSourcesLabels } from '../useSourcesLabels';
import { VendorFloorsInWorkspace } from '../../../Inventory/ItemCatalog/VendorFloor/VendorFloor';

export const VendorFloorSource = ({ workspaceId }: { workspaceId: Guid }) => {
    const { text: sources, format } = useSourcesLabels();
    const text = sources.vendor;
    const [result] = VendorFloorsInWorkspace.use({ workspaceId });
    return <>
        <Typography color='text.secondary' sx={{ mb: 1 }}>{text.explanation}        </Typography>
        <QueryState {...result} isEmpty={result.hasData && result.data.length === 0} emptyMessage={text.empty}>
            {result.data.length > 0 && <TableContainer component={Paper} variant='outlined' sx={{ maxHeight: 360 }}>
                <Table stickyHeader size='small' aria-label={text.tableLabel} sx={scrollTableSx}>
                    <TableHead><TableRow><TableCell>{text.item}</TableCell><TableCell>{text.perUnit}</TableCell><TableCell>{text.evidence}</TableCell></TableRow></TableHead>
                    <TableBody>{result.data.map(({ itemName, quote }) => (
                        <TableRow key={quote.itemId}>
                            <TableCell component='th' scope='row'>{format.fill(text.itemLine, { item: itemName, id: quote.itemId })}</TableCell>
                            <TableCell><Money copper={quote.unitCopper} /></TableCell>
                            <TableCell><VendorFloorEvidence quote={quote} /></TableCell>
                        </TableRow>
                    ))}</TableBody>
                </Table>
            </TableContainer>}
        </QueryState>
    </>;
};
