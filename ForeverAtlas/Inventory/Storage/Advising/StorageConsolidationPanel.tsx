// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Link as MuiLink, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Link } from 'react-router-dom';
import { Panel } from '../../../Design/Planning';
import { scrollTableSx } from '../../../Design/responsive';
import { useInventoryLabels } from '../../useInventoryLabels';
import type { StorageConsolidation } from './Advising';
import { storageText } from './storageText';

export const StorageConsolidationPanel = ({ items, workspaceId }: { items: readonly StorageConsolidation[]; workspaceId: string }) => {
    const { consolidation: text, item: itemLabel, unknown } = useTranslation(storageText);
    const { format, qty, locationLabel } = useInventoryLabels();
    const searchFor = (tab: string) => `?${new URLSearchParams({ workspace: workspaceId, tab })}`;
    return (
        <Panel title={text.title}>
            <Typography variant='body2' color='text.secondary'>{text.note}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.surplusNote}</Typography>
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
                <MuiLink component={Link} to={{ pathname: '/market', search: searchFor('sell') }}>{text.sell}</MuiLink>
                <MuiLink component={Link} to={{ pathname: '/inventory', search: searchFor('routing') }}>{text.mail}</MuiLink>
            </Stack>
            {items.length === 0 ? <Typography role='status' variant='body2' color='text.secondary'>{text.empty}</Typography> : (
                <TableContainer tabIndex={0} role='region' aria-label={text.title}>
                    <Table size='small' aria-label={text.title} sx={scrollTableSx}>
                        <TableHead>
                            <TableRow>
                                {[text.item, text.held, text.plan, text.restock, text.surplus, text.stackSize, text.partial].map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                            </TableRow>
                        </TableHead>
                        <TableBody>
                            {items.map(item => (
                                <TableRow key={item.itemId}>
                                    <TableCell component='th' scope='row'>{item.itemName ?? format.fill(itemLabel, { id: item.itemId })}</TableCell>
                                    <TableCell>{qty(item.held)}</TableCell>
                                    <TableCell>{qty(item.planNeed)}</TableCell>
                                    <TableCell>{qty(item.restockNeed)}</TableCell>
                                    <TableCell>{qty(item.surplus)}</TableCell>
                                    <TableCell>{item.stackSize == null ? unknown : qty(item.stackSize)}</TableCell>
                                    <TableCell>{item.partialStacks.length === 0 ? text.noHint : item.partialStacks.map(stack => (
                                        <Typography key={`${stack.characterId}:${stack.location}`} variant='body2'>
                                            {format.fill(text.partialLine, { character: stack.characterName, location: locationLabel(stack.location), count: stack.count })}
                                        </Typography>
                                    ))}</TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
            )}
        </Panel>
    );
};
