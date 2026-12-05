// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback } from 'react';
import { Box, Button, Chip, LinearProgress, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { QuestObservations } from './QuestObservations';
import { QuestLogForCharacter } from './Journal/Journal';
import { AttunementChainsForCharacter } from './Attunements/Attunements';
import { MarkQuestCompleteManually } from './ManualCompletion/ManualCompletion';
import { CompletenessChip } from '../../Design/CompletenessChip';
import { QueryState } from '../../Design/QueryState';
import { formatRelative } from '../../Design/format';
import { CatalogNotice, Panel, RunError, attunementStates, label, questEvidences, stateColor, useRun } from '../progressionShared';

/** Quest journal and attunement chains of one character, with observed and manual state kept apart. */
export const QuestsTab = ({ characterId }: { characterId: Guid }) => {
    const [log, performLog] = QuestLogForCharacter.use({ characterId });
    const [chains, performChains] = AttunementChainsForCharacter.use({ characterId });
    const refresh = useCallback(() => { performLog({ characterId }); performChains({ characterId }); }, [performLog, performChains, characterId]);
    const [complete] = MarkQuestCompleteManually.use();
    const { run, error, busy } = useRun(refresh);
    const entries = log.data?.entries ?? [];

    const mark = (quest: unknown) => {
        complete.characterId = characterId as never;
        complete.quest = quest as never;
        run(complete);
    };

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <CatalogNotice catalog={log.data?.catalog} />
            <RunError error={error} />
            <Panel title='Attunements' action={<CompletenessChip completeness={chains.data?.attunementCompleteness} />}>
                <QueryState isPerforming={chains.isPerforming} hasData={chains.hasData} isAuthorized={chains.isAuthorized} isSuccess={chains.isSuccess} isEmpty={(chains.data?.chains ?? []).length === 0} emptyMessage='The catalog has no attunement chain.'>
                    {(chains.data?.chains ?? []).map(chain => (
                        <Paper key={String(chain.key)} variant='outlined' sx={{ p: 1.5, display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                            <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                <Typography variant='subtitle1' component='h3'>{chain.name}</Typography>
                                <Chip size='small' variant='outlined' label={chain.contentName} />
                                <Chip size='small' color={stateColor(chain.observedState, 2, -1)} variant={chain.observed ? 'filled' : 'outlined'}
                                    label={chain.observed ? `Observed: ${label(attunementStates, chain.observedState).toLowerCase()}` : 'Attunement not observed'} />
                            </Box>
                            <LinearProgress variant='determinate' value={chain.stepCount > 0 ? (chain.stepsCountedComplete / chain.stepCount) * 100 : 0} aria-label={`${chain.name} chain steps`} />
                            <Typography variant='caption' color='text.secondary'>{chain.stepsCountedComplete} of {chain.stepCount} chain steps count as complete (observed or marked by you).</Typography>
                            {chain.steps.map(step => (
                                <Box key={String(step.quest)} sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                    <Chip size='small' color={step.countsAsComplete ? 'success' : 'default'} variant={Number(step.evidence) === 0 ? 'outlined' : 'filled'} label={label(questEvidences, step.evidence)} />
                                    <Typography variant='body2'>{step.name}{step.minLevel != null ? ` (level ${step.minLevel}+)` : ''}</Typography>
                                    {step.conflict && <Chip size='small' color='warning' label='Manual and observed disagree' />}
                                </Box>
                            ))}
                        </Paper>
                    ))}
                </QueryState>
            </Panel>
            <QuestObservations characterId={characterId} />
            <Panel title='Quest journal' action={
                <Box sx={{ display: 'flex', gap: 1, alignItems: 'center' }}>
                    <Typography variant='body2' color='text.secondary'>Observed {log.data?.observedAt ? formatRelative(log.data.observedAt) : 'never'}</Typography>
                    <CompletenessChip completeness={log.data?.completeness} />
                </Box>
            }>
                <QueryState isPerforming={log.isPerforming} hasData={log.hasData} isAuthorized={log.isAuthorized} isSuccess={log.isSuccess} isEmpty={entries.length === 0} emptyMessage='The catalog has no quests.'>
                    {(log.data?.conflicts ?? 0) > 0 && <Typography variant='body2' color='warning.main'>{log.data?.conflicts} quest(s) are marked complete by you but observed as not complete. The observation decides eligibility.</Typography>}
                    {(log.data?.observedCompletedOutsideCatalog ?? 0) > 0 && <Typography variant='caption' color='text.secondary'>{log.data?.observedCompletedOutsideCatalog} observed completed quests are outside the catalog. See Quest progress for their IDs.</Typography>}
                    <TableContainer>
                        <Table size='small' aria-label='Quest journal'>
                            <TableHead>
                                <TableRow>{['Quest', 'Zone', 'Level', 'State', ''].map((h, i) => <TableCell key={i}>{h}</TableCell>)}</TableRow>
                            </TableHead>
                            <TableBody>
                                {entries.map(entry => (
                                    <TableRow key={String(entry.quest)}>
                                        <TableCell>{entry.name}</TableCell>
                                        <TableCell>{entry.zone ?? 'Unknown'}</TableCell>
                                        <TableCell>{entry.minLevel ?? 'Unknown'}</TableCell>
                                        <TableCell>
                                            <Chip size='small' color={entry.countsAsComplete ? 'success' : 'default'} variant={Number(entry.evidence) === 0 ? 'outlined' : 'filled'} label={label(questEvidences, entry.evidence)} />
                                            {entry.manuallyMarked && Number(entry.evidence) !== 4 && <Chip size='small' variant='outlined' label={`Also marked by you${entry.markedAt ? ` ${formatRelative(entry.markedAt)}` : ''}`} sx={{ ml: 0.5 }} />}
                                            {entry.conflict && <Chip size='small' color='warning' label='Conflict' sx={{ ml: 0.5 }} />}
                                        </TableCell>
                                        <TableCell>
                                            {!entry.manuallyMarked && Number(entry.evidence) !== 1 && entry.inCatalog && <Button size='small' disabled={busy} onClick={() => mark(entry.quest)}>Mark complete (manual)</Button>}
                                        </TableCell>
                                    </TableRow>
                                ))}
                            </TableBody>
                        </Table>
                    </TableContainer>
                </QueryState>
            </Panel>
        </Box>
    );
};
