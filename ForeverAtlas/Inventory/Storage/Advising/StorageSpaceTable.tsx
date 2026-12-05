// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { CompletenessChip } from '../../../Design/CompletenessChip';
import { KnowledgeChip, observedLabel, Panel } from '../../../Design/Planning';
import { scrollTableSx } from '../../../Design/responsive';
import { useInventoryLabels } from '../../useInventoryLabels';
import type { StorageCharacter } from './Advising';
import { storageText } from './storageText';

export const StorageSpaceTable = ({ characters }: { characters: readonly StorageCharacter[] }) => {
    const { space: text, unknown } = useTranslation(storageText);
    const { format, qty, locationLabel } = useInventoryLabels();
    const count = (value: number | undefined | null) => value == null ? unknown : qty(value);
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
                            <TableCell>{text.observed}</TableCell>
                        </TableRow>
                    </TableHead>
                    <TableBody>
                        {characters.flatMap(character => (['bags', 'bank'] as const).map(location => {
                            const { age, capacity, freeSlots } = character[location];
                            return (
                                <TableRow key={`${character.characterId}:${location}`}>
                                    <TableCell scope='row' component='th'>{character.name}</TableCell>
                                    <TableCell>{locationLabel(location)}</TableCell>
                                    <TableCell>{count(capacity)}</TableCell>
                                    <TableCell>{count(freeSlots)}</TableCell>
                                    <TableCell>
                                        <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap' }}>
                                            <KnowledgeChip knowledge={age.knowledge} />
                                            {age.isObserved && <CompletenessChip completeness={age.completeness ?? undefined} />}
                                        </Box>
                                        <Typography variant='caption'>{age.isObserved && age.observedAt == null ? unknown : observedLabel(age.observedAt ?? undefined, format.locale)}</Typography>
                                    </TableCell>
                                </TableRow>
                            );
                        }))}
                    </TableBody>
                </Table>
            </TableContainer>
        </Panel>
    );
};
