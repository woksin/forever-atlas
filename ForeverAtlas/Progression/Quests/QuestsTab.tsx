// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback } from 'react';
import { Box, Button, Chip, LinearProgress, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { QuestObservations } from './QuestObservations';
import { QuestLogForCharacter } from './Journal/Journal';
import { AttunementChainsForCharacter } from './Attunements/Attunements';
import { MarkQuestCompleteManually } from './ManualCompletion/ManualCompletion';
import { CompletenessChip } from '../../Design/CompletenessChip';
import { QueryState } from '../../Design/QueryState';
import { formatRelative } from '../../Design/format';
import { fillTemplate } from '../../Localization/fillTemplate';
import { CatalogNotice, Panel, RunError, label, stateColor, useProgressionLabels, useRun } from '../progressionShared';
import { progressionText } from '../progressionText';
import { questsText } from './questsText';
import { scrollTableSx } from '../../Design/responsive';

/** Quest journal and attunement chains of one character, with observed and manual state kept apart. */
export const QuestsTab = ({ characterId }: { characterId: Guid }) => {
    const { tab: text } = useTranslation(questsText);
    const { common: shared } = useTranslation(progressionText);
    const labels = useProgressionLabels();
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
            <Panel title={text.attunements} action={<CompletenessChip completeness={chains.data?.attunementCompleteness} />}>
                <QueryState isPerforming={chains.isPerforming} hasData={chains.hasData} isAuthorized={chains.isAuthorized} isSuccess={chains.isSuccess} isEmpty={(chains.data?.chains ?? []).length === 0} emptyMessage={text.noChains}>
                    {(chains.data?.chains ?? []).map(chain => (
                        <Paper key={String(chain.key)} variant='outlined' sx={{ p: 1.5, display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                            <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                <Typography variant='subtitle1' component='h3'>{chain.name}</Typography>
                                <Chip size='small' variant='outlined' label={chain.contentName} />
                                <Chip size='small' color={stateColor(chain.observedState, 2, -1)} variant={chain.observed ? 'filled' : 'outlined'}
                                    label={chain.observed ? fillTemplate(text.observedState, { state: label(labels.attunementStates, chain.observedState, shared.unknown).toLowerCase() }) : text.notObserved} />
                            </Box>
                            <LinearProgress variant='determinate' value={chain.stepCount > 0 ? (chain.stepsCountedComplete / chain.stepCount) * 100 : 0} aria-label={fillTemplate(text.chainSteps, { name: chain.name })} />
                            <Typography variant='caption' color='text.secondary'>{fillTemplate(text.stepsComplete, { done: chain.stepsCountedComplete, total: chain.stepCount })}</Typography>
                            {chain.steps.map(step => (
                                <Box key={String(step.quest)} sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                    <Chip size='small' color={step.countsAsComplete ? 'success' : 'default'} variant={Number(step.evidence) === 0 ? 'outlined' : 'filled'} label={label(labels.questEvidences, step.evidence, shared.unknown)} />
                                    <Typography variant='body2'>{step.name}{step.minLevel != null ? fillTemplate(text.levelPlus, { level: step.minLevel }) : ''}</Typography>
                                    {step.conflict && <Chip size='small' color='warning' label={text.disagree} />}
                                </Box>
                            ))}
                        </Paper>
                    ))}
                </QueryState>
            </Panel>
            <QuestObservations characterId={characterId} />
            <Panel title={text.journal} action={
                <Box sx={{ display: 'flex', gap: 1, alignItems: 'center' }}>
                    <Typography variant='body2' color='text.secondary'>{fillTemplate(text.observedAt, { when: log.data?.observedAt ? formatRelative(log.data.observedAt) : text.never })}</Typography>
                    <CompletenessChip completeness={log.data?.completeness} />
                </Box>
            }>
                <QueryState isPerforming={log.isPerforming} hasData={log.hasData} isAuthorized={log.isAuthorized} isSuccess={log.isSuccess} isEmpty={entries.length === 0} emptyMessage={text.noQuests}>
                    {(log.data?.conflicts ?? 0) > 0 && <Typography variant='body2' color='warning.main'>{fillTemplate(text.conflicts, { count: log.data?.conflicts ?? 0 })}</Typography>}
                    {(log.data?.observedCompletedOutsideCatalog ?? 0) > 0 && <Typography variant='caption' color='text.secondary'>{fillTemplate(text.outsideCatalog, { count: log.data?.observedCompletedOutsideCatalog ?? 0 })}</Typography>}
                    <TableContainer>
                        <Table size='small' aria-label={text.journal} sx={scrollTableSx}>
                            <TableHead>
                                <TableRow>{[...Object.values(text.columns), ''].map((h, i) => <TableCell key={i}>{h}</TableCell>)}</TableRow>
                            </TableHead>
                            <TableBody>
                                {entries.map(entry => (
                                    <TableRow key={String(entry.quest)}>
                                        <TableCell component='th' scope='row'>{entry.name}</TableCell>
                                        <TableCell>{entry.zone ?? text.unknown}</TableCell>
                                        <TableCell>{entry.minLevel ?? text.unknown}</TableCell>
                                        <TableCell>
                                            <Chip size='small' color={entry.countsAsComplete ? 'success' : 'default'} variant={Number(entry.evidence) === 0 ? 'outlined' : 'filled'} label={label(labels.questEvidences, entry.evidence, shared.unknown)} />
                                            {entry.manuallyMarked && Number(entry.evidence) !== 4 && <Chip size='small' variant='outlined' label={entry.markedAt ? fillTemplate(text.alsoMarkedAt, { when: formatRelative(entry.markedAt) }) : text.alsoMarked} sx={{ ml: 0.5 }} />}
                                            {entry.conflict && <Chip size='small' color='warning' label={text.conflict} sx={{ ml: 0.5 }} />}
                                        </TableCell>
                                        <TableCell>
                                            {!entry.manuallyMarked && Number(entry.evidence) !== 1 && entry.inCatalog && <Button size='small' disabled={busy} onClick={() => mark(entry.quest)}>{text.markComplete}</Button>}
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
