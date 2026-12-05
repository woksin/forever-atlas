// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Chip, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../../Design/QueryState';
import { formatRelative } from '../../../../Design/format';
import { DemoChip, Panel } from '../../../progressionShared';
import { GearSetsForCharacter } from './Listing';
import { GearSetsImport } from './GearSetsImport';
import { gearSetAddons, notFoundPlace, placeLabel } from './gearSetLabels';

type Overview = ReturnType<typeof GearSetsForCharacter.use>[0]['data'][number];
type SetView = Overview['sets'][number];
type SlotView = SetView['slots'][number];

const itemText = (slot: SlotView): string => slot.itemId == null ? '—' : slot.itemName ?? `Item ${slot.itemId}`;

const GearSetCard = ({ set }: { set: SetView }) => (
    <Box component='section' aria-label={`Gear set ${set.name}`} sx={{ display: 'grid', gap: 0.5 }}>
        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
            <Typography component='h3' variant='subtitle1'>{set.name}</Typography>
            <Chip size='small' variant='outlined' label={gearSetAddons[Number(set.source)] ?? 'Unknown addon'} />
            {set.notFound > 0 && <Chip size='small' color='warning' variant='outlined' label={`${set.notFound} not found`} />}
        </Box>
        <Typography variant='caption' color='text.secondary'>
            Saved in the addon: {set.observedAt ? formatRelative(set.observedAt) : 'time unknown (the addon file does not record it)'} · imported {formatRelative(set.importedAt)}
        </Typography>
        <TableContainer>
            <Table size='small' aria-label={`Slots of gear set ${set.name}`}>
                <TableHead>
                    <TableRow>
                        <TableCell>Slot</TableCell>
                        <TableCell>Item</TableCell>
                        <TableCell>Last observed</TableCell>
                    </TableRow>
                </TableHead>
                <TableBody>
                    {set.slots.map(slot => (
                        <TableRow key={slot.slot}>
                            <TableCell>{slot.slotName}</TableCell>
                            <TableCell>{itemText(slot)}</TableCell>
                            <TableCell>
                                {Number(slot.place) === notFoundPlace
                                    ? <Typography variant='body2' color='warning.main'>{placeLabel(slot.place)}</Typography>
                                    : placeLabel(slot.place)}
                            </TableCell>
                        </TableRow>
                    ))}
                </TableBody>
            </Table>
        </TableContainer>
    </Box>
);

/** Read-only list of a character's imported ItemRack and Outfitter gear sets, with the import below it. */
export const GearSetsPanel = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const [query] = GearSetsForCharacter.use({ workspaceId, characterId });
    const overview = query.data[0];
    const unobserved = overview
        ? [!overview.equipmentObserved && 'equipment', !overview.bagsObserved && 'bags', !overview.bankObserved && 'bank'].filter(Boolean)
        : [];
    return (
        <QueryState {...query} isEmpty={!overview} emptyMessage='No observed character data.'>
            {overview && (
                <Panel title='Gear sets' action={<DemoChip isDemo={overview.isDemo} />}>
                    <Box sx={{ display: 'grid', gap: 2 }}>
                        <Typography variant='body2' color='text.secondary'>
                            Read-only copies of the sets saved in ItemRack or Outfitter. Items are matched by item id against this character&rsquo;s
                            observed equipment, bags, bank and mail; enchants and random suffixes are not compared. Items in a gear set are kept by the sell advisor.
                        </Typography>
                        {overview.sets.length > 0 && unobserved.length > 0 && (
                            <Alert severity='info'>Not observed for this character yet: {unobserved.join(', ')}. Items held there show as not found.</Alert>
                        )}
                        {overview.sets.length === 0
                            ? <Typography color='text.secondary'>No gear sets imported for this character.</Typography>
                            : overview.sets.map((set, index) => <GearSetCard key={`${set.source}-${set.name}-${index}`} set={set} />)}
                        <GearSetsImport workspaceId={workspaceId} characterId={characterId} isDemo={overview.isDemo} />
                    </Box>
                </Panel>
            )}
        </QueryState>
    );
};
