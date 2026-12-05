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
    const families: Record<number, string> = {
        0: text.general, 1: text.quiver, 2: text.ammoPouch, 4: text.soul, 8: text.leatherworking,
        16: text.inscription, 32: text.herb, 64: text.enchanting, 128: text.engineering,
        256: text.keyring, 512: text.gem, 1024: text.mining,
    };
    const containerType = (keyring: boolean, family: number | undefined | null) => keyring ? text.keyring :
        family == null ? text.unknownFamily : families[family] ?? format.fill(text.otherFamily, { id: qty(family) });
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
                            <TableCell>{text.families}</TableCell>
                            <TableCell>{text.capacityObserved}</TableCell>
                            <TableCell>{text.observed}</TableCell>
                        </TableRow>
                    </TableHead>
                    <TableBody>
                        {characters.flatMap(character => (['bags', 'bank'] as const).map(location => {
                            const { age, capacityAge, capacity, freeSlots, families: bagFamilies, capacitySource, mainBankFreeSlots } = character[location];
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
                                        {!bagFamilies?.length ? unknown : bagFamilies.map(bag => (
                                            <Typography key={bag.keyring ? 'keyring' : bag.family ?? 'unknown'} variant='body2'>
                                                {format.fill(text.specialSlots, {
                                                    type: containerType(bag.keyring, bag.family),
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
