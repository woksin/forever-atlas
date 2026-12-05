// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Chip, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../../Design/QueryState';
import { formatRelative } from '../../../../Design/format';
import { DemoChip, Panel } from '../../../progressionShared';
import { fillTemplate } from '../../../../Localization/fillTemplate';
import { gearText, GearText } from '../../gearText';
import { GearSetsForCharacter } from './Listing';
import { GearSetsImport } from './GearSetsImport';
import { gearSetAddons, notFoundPlace, placeLabel } from './gearSetLabels';
import { scrollTableSx } from '../../../../Design/responsive';

type Overview = ReturnType<typeof GearSetsForCharacter.use>[0]['data'][number];
type SetView = Overview['sets'][number];
type SlotView = SetView['slots'][number];

const itemText = (slot: SlotView, text: GearText['sets']): string => slot.itemId == null ? '—' : slot.itemName ?? fillTemplate(text.itemFallback, { id: slot.itemId });

const GearSetCard = ({ set }: { set: SetView }) => {
    const { common, sets: text } = useTranslation(gearText);
    return (
    <Box component='section' aria-label={fillTemplate(text.gearSet, { name: set.name })} sx={{ display: 'grid', gap: 0.5 }}>
        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
            <Typography component='h3' variant='subtitle1'>{set.name}</Typography>
            <Chip size='small' variant='outlined' label={gearSetAddons[Number(set.source)] ?? text.unknownAddon} />
            {set.notFound > 0 && <Chip size='small' color='warning' variant='outlined' label={fillTemplate(text.notFound, { count: set.notFound })} />}
        </Box>
        <Typography variant='caption' color='text.secondary'>
            {fillTemplate(text.saved, { when: set.observedAt ? formatRelative(set.observedAt) : text.timeUnknown, imported: formatRelative(set.importedAt) })}
        </Typography>
        <TableContainer>
            <Table size='small' aria-label={fillTemplate(text.slotsOf, { name: set.name })} sx={scrollTableSx}>
                <TableHead>
                    <TableRow>
                        <TableCell>{text.slot}</TableCell>
                        <TableCell>{text.item}</TableCell>
                        <TableCell>{text.lastObserved}</TableCell>
                    </TableRow>
                </TableHead>
                <TableBody>
                    {set.slots.map(slot => (
                        <TableRow key={slot.slot}>
                            <TableCell component='th' scope='row'>{slot.slotName}</TableCell>
                            <TableCell>{itemText(slot, text)}</TableCell>
                            <TableCell>
                                {Number(slot.place) === notFoundPlace
                                    ? <Typography variant='body2' color='warning.main'>{placeLabel(text.places, slot.place, common.unknown)}</Typography>
                                    : placeLabel(text.places, slot.place, common.unknown)}
                            </TableCell>
                        </TableRow>
                    ))}
                </TableBody>
            </Table>
        </TableContainer>
    </Box>
    );
};

/** Read-only list of a character's imported ItemRack and Outfitter gear sets, with the import below it. */
export const GearSetsPanel = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const { sets: text } = useTranslation(gearText);
    const [query] = GearSetsForCharacter.use({ workspaceId, characterId });
    const overview = query.data[0];
    const unobserved = overview
        ? [!overview.equipmentObserved && text.equipment, !overview.bagsObserved && text.bags, !overview.bankObserved && text.bank].filter(Boolean)
        : [];
    return (
        <QueryState {...query} isEmpty={!overview} emptyMessage={text.empty}>
            {overview && (
                <Panel title={text.title} action={<DemoChip isDemo={overview.isDemo} />}>
                    <Box sx={{ display: 'grid', gap: 2 }}>
                        <Typography variant='body2' color='text.secondary'>
                            {text.intro}
                        </Typography>
                        {overview.sets.length > 0 && unobserved.length > 0 && (
                            <Alert severity='info'>{fillTemplate(text.unobservedNote, { list: unobserved.join(', ') })}</Alert>
                        )}
                        {overview.sets.length === 0
                            ? <Typography color='text.secondary'>{text.none}</Typography>
                            : overview.sets.map((set, index) => <GearSetCard key={`${set.source}-${set.name}-${index}`} set={set} />)}
                        <GearSetsImport workspaceId={workspaceId} characterId={characterId} isDemo={overview.isDemo} />
                    </Box>
                </Panel>
            )}
        </QueryState>
    );
};
