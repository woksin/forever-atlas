// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { formatInstant, formatSignedCopper } from '../../Farming/money';
import type { CharacterNames } from '../../Farming/useCharacterNames';
import type { LedgerStatement } from '../Statement/Statement';

type Props = {
    statement?: LedgerStatement | null;
    characterId?: string;
    characters: CharacterNames;
};

export const JournalatorEvidencePanel = ({ statement, characterId, characters }: Props) => {
    const rows = statement?.journalatorEvidence ?? [];
    const total = statement?.totalJournalatorEvidence ?? 0;
    const visible = characterId ? rows.filter(row => row.characterId.toString() === characterId) : rows;
    if (!visible.length) return null;

    return (
        <Paper variant='outlined' component='section' aria-labelledby='ledger-journalator-title' sx={{ p: 2 }}>
            <Typography id='ledger-journalator-title' variant='h2' component='h2'>Journalator evidence</Typography>
            <Typography color='text.secondary'>These rows are not included in realized totals.</Typography>
            <TableContainer>
                <Table size='small' aria-label='Journalator evidence rows'>
                    <TableHead>
                        <TableRow>
                            <TableCell>Time logged</TableCell><TableCell>Character</TableCell><TableCell>Activity</TableCell>
                            <TableCell>Source</TableCell><TableCell>Reported cash</TableCell><TableCell>Why not counted</TableCell>
                        </TableRow>
                    </TableHead>
                    <TableBody>
                        {visible.map(row => (
                            <TableRow key={row.key.toString()}>
                                <TableCell>{formatInstant(row.at)}</TableCell>
                                <TableCell>{characters.nameOf(row.characterId)}</TableCell>
                                <TableCell>{row.description}</TableCell>
                                <TableCell>{row.source}</TableCell>
                                <TableCell>{row.signedCopper == null ? '—' : formatSignedCopper(row.signedCopper, true)}</TableCell>
                                <TableCell>{row.reason}</TableCell>
                            </TableRow>
                        ))}
                    </TableBody>
                </Table>
            </TableContainer>
            {total > rows.length && <Typography variant='caption' color='text.secondary'>Showing only the newest {rows.length} of {total} evidence rows.</Typography>}
        </Paper>
    );
};
