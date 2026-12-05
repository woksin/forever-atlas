// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { CompletenessChip } from '../../../Design/CompletenessChip';
import { KnowledgeChip, observedLabel, Panel } from '../../../Design/Planning';
import { scrollTableSx } from '../../../Design/responsive';
import { useInventoryLabels } from '../../useInventoryLabels';
import type { StorageCharacter, StorageSpace } from './Advising';
import { storageText } from './storageText';

const ObservationCell = ({ snapshot, unknown, locale, source }: {
    snapshot: StorageSpace['age']; unknown: string; locale: string | undefined; source?: string | null;
}) => (
    <TableCell>
        <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap' }}>
            <KnowledgeChip knowledge={snapshot.knowledge} />
            {snapshot.isObserved && <CompletenessChip completeness={snapshot.completeness ?? undefined} />}
        </Box>
        <Typography variant='caption'>
            {snapshot.isObserved && snapshot.observedAt == null ? unknown : observedLabel(snapshot.observedAt ?? undefined, locale)}
        </Typography>
        {source && <Typography variant='caption' display='block'>{source}</Typography>}
    </TableCell>
);

export const StorageSpaceTable = ({ characters }: { characters: readonly StorageCharacter[] }) => {
    const { space: text, unknown } = useTranslation(storageText);
    const { format, qty, locationLabel } = useInventoryLabels();
    const count = (value: number | undefined | null) => value == null ? unknown : qty(value);
    const sourceLabels = new Map([
        ['forever-atlas-addon', text.sourceAddon],
        ['datastore', text.sourceDataStore],
    ]);
    const subclasses: Record<number, string> = {
        1: text.soul, 2: text.herb, 3: text.enchanting, 4: text.engineering,
        5: text.gem, 6: text.mining, 7: text.leatherworking, 8: text.inscription,
    };
    const containerType = (id: number, subclass: number | undefined | null) => {
        if (id === -2) return text.keyring;
        if (subclass == null) return unknown;
        return subclasses[subclass] ?? format.fill(text.other, { id: qty(subclass) });
    };
    return (
        <Panel title={text.title}>
            <Typography variant='body2' color='text.secondary'>{text.note}</Typography>
            <TableContainer tabIndex={0} role='region' aria-label={text.title}>
                <Table size='small' aria-label={text.title} sx={scrollTableSx}>
                    <TableHead>
                        <TableRow>
                            <TableCell>{text.character}</TableCell>
                            <TableCell>{text.location}</TableCell>
                            <TableCell>{text.capacity}</TableCell>
                            <TableCell>{text.free}</TableCell>
                            <TableCell>{text.special}</TableCell>
                            <TableCell>{text.capacityObserved}</TableCell>
                            <TableCell>{text.observed}</TableCell>
                        </TableRow>
                    </TableHead>
                    <TableBody>
                        {characters.flatMap(character => (['bags', 'bank'] as const).map(location => {
                            const { age, capacityAge, capacity, freeSlots, specialContainers, capacitySource, mainBankFreeSlots } = character[location];
                            return (
                                <TableRow key={`${character.characterId}:${location}`}>
                                    <TableCell scope='row' component='th'>{character.name}</TableCell>
                                    <TableCell>{locationLabel(location)}</TableCell>
                                    <TableCell>{count(capacity)}</TableCell>
                                    <TableCell>
                                        {count(freeSlots)}
                                        {mainBankFreeSlots != null && <Typography variant='body2'>{format.fill(text.mainBankFree, { free: qty(mainBankFreeSlots) })}</Typography>}
                                    </TableCell>
                                    <TableCell>
                                        {specialContainers.length === 0 ? (capacityAge.isObserved && mainBankFreeSlots == null ? text.noneDetected : unknown) :
                                            specialContainers.map(bag => (
                                                <Typography key={bag.id} variant='body2'>
                                                    {format.fill(text.specialSlots, {
                                                        type: containerType(bag.id, bag.bagSubclass),
                                                        free: count(bag.freeSlots), total: count(bag.capacity),
                                                    })}
                                                </Typography>
                                            ))}
                                    </TableCell>
                                    <ObservationCell snapshot={capacityAge} unknown={unknown} locale={format.locale}
                                        source={sourceLabels.get(capacitySource ?? '') ?? capacitySource} />
                                    <ObservationCell snapshot={age} unknown={unknown} locale={format.locale} />
                                </TableRow>
                            );
                        }))}
                    </TableBody>
                </Table>
            </TableContainer>
        </Panel>
    );
};
