// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Money, observedLabel, Panel } from '../../../Design/Planning';
import { scrollTableSx } from '../../../Design/responsive';
import { useInventoryLabels } from '../../useInventoryLabels';
import type { StorageCharacter, StorageVendorItem } from './Advising';
import { storageText } from './storageText';

const CharacterVendorItems = ({ character }: { character: StorageCharacter }) => {
    const { vendor: text, item: itemLabel, unknown } = useTranslation(storageText);
    const { format, qty } = useInventoryLabels();
    const evidence = (item: StorageVendorItem) => item.isCandidate ? text.poor
        : item.quality == null && item.unitCopper == null ? text.bothUnknown
            : item.quality == null ? text.qualityUnknown : text.priceUnknown;

    return (
        <Box component='section' sx={{ minWidth: 0 }}>
            <Typography variant='h6' component='h3'>{character.name}</Typography>
            <Typography component='div' variant='body2' sx={{ mb: 1 }}>
                {format.parts(text.total, { value: <Money copper={character.vendorTotalCopper} /> })}
            </Typography>
            {character.vendorItems.length === 0 ? <Typography variant='body2' color='text.secondary'>{text.empty}</Typography> : (
                <TableContainer tabIndex={0} role='region' aria-label={character.name}>
                    <Table size='small' aria-label={character.name} sx={scrollTableSx}>
                        <TableHead>
                            <TableRow>
                                {[text.item, text.quantity, text.evidence, text.price, text.value].map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                            </TableRow>
                        </TableHead>
                        <TableBody>
                            {character.vendorItems.map(item => (
                                <TableRow key={item.itemId}>
                                    <TableCell component='th' scope='row'>{item.itemName ?? format.fill(itemLabel, { id: item.itemId })}</TableCell>
                                    <TableCell>{qty(item.quantity)}</TableCell>
                                    <TableCell>
                                        <Typography variant='body2'>{evidence(item)}</Typography>
                                        {item.catalogObservedAt && <Typography variant='caption' color='text.secondary'>{observedLabel(item.catalogObservedAt, format.locale)}</Typography>}
                                    </TableCell>
                                    <TableCell><Money copper={item.unitCopper} /></TableCell>
                                    <TableCell>{item.isCandidate ? <Money copper={item.valueCopper} /> : unknown}</TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
            )}
        </Box>
    );
};

export const StorageVendorPanel = ({ characters }: { characters: readonly StorageCharacter[] }) => {
    const { vendor: text } = useTranslation(storageText);
    return (
        <Panel title={text.title}>
            <Typography variant='body2' color='text.secondary'>{text.note}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.caveat}</Typography>
            {characters.map(character => <CharacterVendorItems key={character.characterId.toString()} character={character} />)}
        </Panel>
    );
};
