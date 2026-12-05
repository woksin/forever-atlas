// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { Box, Paper, Table, TableBody, TableCell, TableHead, TableRow, Typography } from '@mui/material';
import { completenessLabel } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { formatInstant, formatSignedCopper } from '../../../Farming/money';
import type { CharacterNames } from '../../../Farming/useCharacterNames';
import { CharacterGoldHistory, GoldHistoryInWorkspace } from './History';
import { panelPadding, scrollTableSx } from '../../../Design/responsive';

const CharacterHistory = ({ history, name }: { history: CharacterGoldHistory; name: string }) => {
    const label = history.isDemo ? `${name} (demo)` : name;
    const latest = history.points[0];
    if (!latest) return <Typography variant='body2'>{label} · No dated gold observations</Typography>;

    return (
        <Box component='details'>
            <Typography component='summary' variant='body2' sx={{ cursor: 'pointer' }}>
                {label} · {formatSignedCopper(latest.copper)} last observed · {completenessLabel(latest.completeness)}
            </Typography>
            <Table size='small' aria-label={`Gold observations for ${label}`} sx={scrollTableSx}>
                <TableHead>
                    <TableRow>
                        <TableCell>Observed at</TableCell>
                        <TableCell align='right'>Gold</TableCell>
                        <TableCell>Completeness</TableCell>
                    </TableRow>
                </TableHead>
                <TableBody>
                    {history.points.map(point => (
                        <TableRow key={new Date(point.observedAt).toISOString()}>
                            <TableCell>{formatInstant(point.observedAt)}</TableCell>
                            <TableCell align='right'>{formatSignedCopper(point.copper)}</TableCell>
                            <TableCell>{completenessLabel(point.completeness)}</TableCell>
                        </TableRow>
                    ))}
                </TableBody>
            </Table>
        </Box>
    );
};

export const GoldHistoryPanel = ({ workspaceId, characters }: { workspaceId: string; characters: CharacterNames }) => {
    const [result] = GoldHistoryInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const histories = [...result.data].sort((left, right) => characters.nameOf(left.id).localeCompare(characters.nameOf(right.id)));

    return (
        <Paper variant='outlined' component='section' aria-labelledby='gold-history-title' sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Typography id='gold-history-title' variant='h2' component='h2'>Observed gold history</Typography>
            <Typography color='text.secondary'>Latest import observation per UTC day, up to 30 days with observations per character. Gaps do not mean zero gold.</Typography>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={histories.length === 0} emptyMessage='No imported characters yet.'>
                {histories.map(history => <CharacterHistory key={history.id.toString()} history={history} name={characters.nameOf(history.id)} />)}
            </QueryState>
        </Paper>
    );
};
