// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { AddonCostsInWorkspace } from '../../Accounts/Import/AddonCost/AddonCost';
import type { CharacterDirectoryEntry } from '../../Characters/Roster/Directory/Directory';
import { QueryState } from '../../Design/QueryState';
import { scrollTableSx } from '../../Design/responsive';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { addonCostText } from './addonCostText';

export const AddonCostReport = ({ characters }: { characters: readonly CharacterDirectoryEntry[] }) => {
    const text = useTranslation(addonCostText);
    const format = useMessageFormat();
    const { selected } = useSelectedWorkspace();
    const [result] = AddonCostsInWorkspace.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);
    if (!selected) return null;

    const readings = new Map((result.data ?? []).map(row => [row.id.toString(), row.reading] as const));
    const counter = (value?: number | null) => value == null ? text.unknown : format.number(value, 2);
    return (
        <Box component='section' sx={{ display: 'grid', gap: 1 }}>
            <Typography variant='h6' component='h2'>{text.heading}</Typography>
            <Typography color='text.secondary'>{text.answer}</Typography>
            <Typography color='text.secondary'>{text.note}</Typography>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={characters.length === 0} emptyMessage={text.empty}>
                <TableContainer component={Paper} variant='outlined'>
                    <Table size='small' aria-label={text.heading} sx={scrollTableSx}>
                        <TableHead><TableRow>
                            <TableCell>{text.character}</TableCell><TableCell>{text.observedAt}</TableCell>
                            <TableCell>{text.memory}</TableCell><TableCell>{text.cpu}</TableCell><TableCell>{text.saved}</TableCell>
                        </TableRow></TableHead>
                        <TableBody>{characters.map(character => {
                            const id = character.id.toString();
                            const reading = readings.get(id);
                            return <TableRow key={id}>
                                <TableCell component='th' scope='row'>{character.name}</TableCell>
                                <TableCell>{reading ? format.dateTime(reading.observedAt) : text.unknown}</TableCell>
                                <TableCell>{counter(reading?.memoryKiB)}</TableCell>
                                <TableCell>{counter(reading?.cpuMilliseconds)}</TableCell>
                                <TableCell>{reading?.savedVariablesEstimatedBytes == null ? text.unknown : reading.savedVariablesEstimatedBytes.toLocaleString(format.locale)}</TableCell>
                            </TableRow>;
                        })}</TableBody>
                    </Table>
                </TableContainer>
            </QueryState>
        </Box>
    );
};
