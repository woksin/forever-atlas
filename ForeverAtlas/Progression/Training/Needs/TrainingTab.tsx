// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Chip, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { TrainingNeedsForCharacter } from './Needs';
import { QueryState } from '../../../Design/QueryState';
import { formatRelative } from '../../../Design/format';
import { CatalogNotice, Notes, Panel, copperOrUnknown, label, stateColor, trainingKinds, trainingStates } from '../../progressionShared';

/** Trainer and riding needs of one character. */
export const TrainingTab = ({ characterId }: { characterId: Guid }) => {
    const [result] = TrainingNeedsForCharacter.use({ characterId });
    const data = result.data;
    const needs = data?.needs ?? [];

    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!data || !data.name} emptyMessage='Character not found.'>
            {data && (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                    <CatalogNotice catalog={data.catalog} />
                    <Notes title='Unknown or blocking' items={data.blocking} severity='warning' />
                    <Panel title='Training'>
                        <Typography variant='body2' color='text.secondary'>
                            Money observed: {copperOrUnknown(data.observedCopper, 'not observed')}{data.copperObservedAt ? ` (${formatRelative(data.copperObservedAt)})` : ''}.
                            Known cost of entries meeting their requirements: {copperOrUnknown(data.availableKnownCostCopper)}
                            {data.availableWithUnknownCost > 0 ? `, plus ${data.availableWithUnknownCost} with unknown cost` : ''}.
                        </Typography>
                        {needs.length === 0 ? <Typography color='text.secondary'>The catalog has no training entry for this character.</Typography> : (
                            <TableContainer>
                                <Table size='small' aria-label='Training needs'>
                                    <TableHead>
                                        <TableRow>{['Entry', 'Kind', 'Level', 'Cost', 'State', 'Benefit'].map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                                    </TableHead>
                                    <TableBody>
                                        {needs.map(need => (
                                            <TableRow key={need.key}>
                                                <TableCell>{need.name}{need.provenance.isFixture && <Chip size='small' variant='outlined' label='Fixture' sx={{ ml: 1 }} />}</TableCell>
                                                <TableCell>{label(trainingKinds, need.kind)}</TableCell>
                                                <TableCell>{need.requiredLevel}{need.levelsAway != null ? ` (${need.levelsAway} away)` : ''}</TableCell>
                                                <TableCell>
                                                    {copperOrUnknown(need.costCopper, 'Cost unknown')}
                                                    {need.affordable === false && <Typography variant='caption' color='error' component='div'>Short by {copperOrUnknown(need.shortfallCopper)}</Typography>}
                                                </TableCell>
                                                <TableCell>
                                                    <Chip size='small' color={stateColor(need.state, 1, -1)} variant={Number(need.state) === 0 ? 'outlined' : 'filled'} label={label(trainingStates, need.state)} />
                                                    <Typography variant='caption' color='text.secondary' component='div'>{need.reason}</Typography>
                                                </TableCell>
                                                <TableCell>{need.benefit}</TableCell>
                                            </TableRow>
                                        ))}
                                    </TableBody>
                                </Table>
                            </TableContainer>
                        )}
                    </Panel>
                    <Notes title='Not modeled' items={data.notModeled} />
                </Box>
            )}
        </QueryState>
    );
};
