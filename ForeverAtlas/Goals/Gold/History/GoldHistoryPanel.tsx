// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { goalsText } from '../../goalsText';
import { Box, Paper, Table, TableBody, TableCell, TableHead, TableRow, Typography } from '@mui/material';
import { completenessLabel } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { formatInstant, formatSignedCopper } from '../../../Farming/money';
import type { CharacterNames } from '../../../Farming/useCharacterNames';
import { CharacterGoldHistory, GoldHistoryInWorkspace } from './History';
import { panelPadding, scrollTableSx } from '../../../Design/responsive';

const CharacterHistory = ({ history, name }: { history: CharacterGoldHistory; name: string }) => {
    const { history: text } = useTranslation(goalsText);
    const format = useMessageFormat();
    const locale = format.locale;
    const label = history.isDemo ? format.fill(text.demoSuffix, { name }) : name;
    const latest = history.points[0];
    if (!latest) return <Typography variant='body2'>{format.fill(text.none, { label })}</Typography>;

    return (
        <Box component='details'>
            <Typography component='summary' variant='body2' sx={{ cursor: 'pointer' }}>
                {format.fill(text.summary, { label, gold: formatSignedCopper(latest.copper, false, locale), completeness: completenessLabel(latest.completeness, locale) })}
            </Typography>
            <Table size='small' aria-label={format.fill(text.tableLabel, { label })} sx={scrollTableSx}>
                <TableHead>
                    <TableRow>
                        <TableCell>{text.observedAt}</TableCell>
                        <TableCell align='right'>{text.gold}</TableCell>
                        <TableCell>{text.completeness}</TableCell>
                    </TableRow>
                </TableHead>
                <TableBody>
                    {history.points.map(point => (
                        <TableRow key={new Date(point.observedAt).toISOString()}>
                            <TableCell>{formatInstant(point.observedAt, undefined, locale)}</TableCell>
                            <TableCell align='right'>{formatSignedCopper(point.copper, false, locale)}</TableCell>
                            <TableCell>{completenessLabel(point.completeness, locale)}</TableCell>
                        </TableRow>
                    ))}
                </TableBody>
            </Table>
        </Box>
    );
};

export const GoldHistoryPanel = ({ workspaceId, characters }: { workspaceId: string; characters: CharacterNames }) => {
    const { history: text } = useTranslation(goalsText);
    const [result] = GoldHistoryInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const histories = [...result.data].sort((left, right) => characters.nameOf(left.id).localeCompare(characters.nameOf(right.id)));

    return (
        <Paper variant='outlined' component='section' aria-labelledby='gold-history-title' sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Typography id='gold-history-title' variant='h2' component='h2'>{text.title}</Typography>
            <Typography color='text.secondary'>{text.intro}</Typography>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={histories.length === 0} emptyMessage={text.empty}>
                {histories.map(history => <CharacterHistory key={history.id.toString()} history={history} name={characters.nameOf(history.id)} />)}
            </QueryState>
        </Paper>
    );
};
