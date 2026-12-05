// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Button, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { OverviewForWorkspace } from './Overview';
import { QueryState } from '../../../Design/QueryState';
import { CatalogNotice, DemoChip, Panel, formatInstant, gearRoles, label } from '../../progressionShared';

export interface HubOverviewProps {
    workspaceId: Guid;
    onOpen: (tab: string, characterId?: string) => void;
}

const countOrUnknown = (value: number | undefined | null, suffix = ''): string => value == null ? 'Unknown' : `${value}${suffix}`;

/** Progression hub: one card per character and the raid plans that have not passed. */
export const HubOverview = ({ workspaceId, onOpen }: HubOverviewProps) => {
    const [result] = OverviewForWorkspace.use({ workspaceId });
    const data = result.data;
    const characters = data?.characters ?? [];
    const raids = data?.raids ?? [];

    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={characters.length === 0} emptyMessage='No characters yet. Load the demo workspace or import SavedVariables from Settings.'>
            <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                <CatalogNotice catalog={data?.catalog} />
                <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: 'repeat(auto-fill, minmax(320px, 1fr))' }}>
                    {characters.map(card => {
                        const id = card.characterId.toString();
                        return (
                            <Paper key={id} variant='outlined' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1 }}>
                                <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
                                    <Typography variant='h6' component='h2'>{String(card.name)}</Typography>
                                    <DemoChip isDemo={card.isDemo} />
                                </Box>
                                <Typography variant='body2' color='text.secondary'>
                                    {card.level != null ? `Level ${card.level}` : 'Level unknown'} · {card.class ?? 'Class unknown'}
                                </Typography>
                                <Typography variant='body2'>
                                    Build: {card.buildRole != null ? `${label(gearRoles, card.buildRole)} · ${card.buildStage} · ${card.weightSetName}` : 'none selected'}
                                </Typography>
                                <Typography variant='body2'>
                                    Gear: {countOrUnknown(card.recommendedUpgrades, ' slots with an upgrade')} · {card.openGearGoals} open goals
                                </Typography>
                                <Typography variant='body2'>Attunements: {countOrUnknown(card.attunementsComplete)} of {card.attunementsTotal} complete</Typography>
                                <Typography variant='body2'>Reputation goals: {countOrUnknown(card.reputationGoalsReached)} of {card.reputationGoals} reached</Typography>
                                <Typography variant='body2'>Training entries meeting requirements: {countOrUnknown(card.trainingAvailable)}</Typography>
                                {card.nextSteps.length > 0 && (
                                    <Box>
                                        <Typography variant='subtitle2'>Next steps</Typography>
                                        <Box component='ul' sx={{ m: 0, pl: 2.5 }}>{card.nextSteps.map(step => <li key={step}><Typography variant='body2' component='span'>{step}</Typography></li>)}</Box>
                                    </Box>
                                )}
                                {card.unknown.length > 0 && (
                                    <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap' }}>
                                        {card.unknown.map(item => <Chip key={item} size='small' variant='outlined' label={item} />)}
                                    </Box>
                                )}
                                <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', mt: 'auto' }}>
                                    <Button size='small' onClick={() => onOpen('gear', id)}>Gear</Button>
                                    <Button size='small' onClick={() => onOpen('leveling', id)}>Leveling</Button>
                                    <Button size='small' onClick={() => onOpen('quests', id)}>Quests</Button>
                                    <Button size='small' onClick={() => onOpen('training', id)}>Training</Button>
                                </Box>
                            </Paper>
                        );
                    })}
                </Box>
                <Panel title='Upcoming raid plans' action={<Button size='small' onClick={() => onOpen('raids')}>Open raids</Button>}>
                    {raids.length === 0 ? <Typography color='text.secondary'>No raid plan is scheduled.</Typography> : (
                        <TableContainer>
                            <Table size='small' aria-label='Upcoming raid plans'>
                                <TableHead>
                                    <TableRow>{['Content', 'Planned', 'Characters', 'Ready', 'Not ready', 'Undetermined'].map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                                </TableHead>
                                <TableBody>
                                    {raids.map(raid => (
                                        <TableRow key={raid.raidPlanId.toString()}>
                                            <TableCell>{raid.contentName}</TableCell>
                                            <TableCell>{formatInstant(raid.plannedAt, raid.timeZoneId)}</TableCell>
                                            <TableCell>{raid.characters}</TableCell>
                                            <TableCell>{raid.ready}</TableCell>
                                            <TableCell>{raid.notReady}</TableCell>
                                            <TableCell>{raid.undetermined}</TableCell>
                                        </TableRow>
                                    ))}
                                </TableBody>
                            </Table>
                        </TableContainer>
                    )}
                </Panel>
            </Box>
        </QueryState>
    );
};
