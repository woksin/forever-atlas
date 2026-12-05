// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Button, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ledgerText } from '../../ledgerText';
import { useLedgerLabels } from '../../useLedgerLabels';
import { LedgerLine } from '../../Statement/Statement';
import { ViewForWorkspace } from './Candidates';
import { LinkCashFlows } from '../Linking/Linking';
import { UnlinkCashFlows } from '../Unlinking/Unlinking';
import { DismissDuplicateCandidate } from '../Dismissing/Dismissing';
import { QueryState } from '../../../Design/QueryState';
import { CharacterNames } from '../../../Farming/useCharacterNames';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { formatInstant, formatSignedCopper } from '../../../Farming/money';
import { panelPadding, scrollTableSx } from '../../../Design/responsive';

const LineSummary = ({ line, characters }: { line: LedgerLine; characters: CharacterNames }) => {
    const { categoryLabels, originLabels } = useLedgerLabels();
    return (
    <Box>
        <Typography variant='body2'>{originLabels[line.origin]}: {categoryLabels[line.category]}</Typography>
        <Typography variant='caption' color='text.secondary' component='div'>
            {formatInstant(line.at)} · {characters.nameOf(line.characterId)}{line.description ? ` · ${line.description}` : ''}
        </Typography>
    </Box>
    );
};

const CandidateActions = ({ workspaceId, first, second }: { workspaceId: string; first: LedgerLine; second: LedgerLine }) => {
    const { reconcile: text } = useTranslation(ledgerText);
    const [link] = LinkCashFlows.use();
    const [dismiss] = DismissDuplicateCandidate.use();
    const runner = useCommandRunner();
    // The user chooses which record stays counted; the other is excluded and keeps its provenance.
    const keep = (primary: LedgerLine, secondary: LedgerLine) => runner.run(() => {
        link.workspaceId = Guid.parse(workspaceId) as never;
        link.primaryKey = primary.key;
        link.secondaryKey = secondary.key;
        return link.execute();
    }, text.linkFailed);
    return (
        <Box role='group' aria-label={text.pairActionsAria} sx={{ display: 'flex', flexWrap: 'wrap', gap: 0.5 }}>
            <Button size='small' disabled={runner.busy} onClick={() => keep(first, second)}>{text.keepFirst}</Button>
            <Button size='small' disabled={runner.busy} onClick={() => keep(second, first)}>{text.keepSecond}</Button>
            <Button size='small' disabled={runner.busy} onClick={() => runner.run(() => {
                dismiss.workspaceId = Guid.parse(workspaceId) as never;
                dismiss.firstKey = first.key;
                dismiss.secondKey = second.key;
                return dismiss.execute();
            }, text.dismissFailed)}>{text.different}</Button>
            {runner.error && <Typography variant='caption' color='error' component='div' role='alert'>{runner.error}</Typography>}
        </Box>
    );
};

const UnlinkButton = ({ workspaceId, line }: { workspaceId: string; line: LedgerLine }) => {
    const { reconcile: text } = useTranslation(ledgerText);
    const [command] = UnlinkCashFlows.use();
    const format = useMessageFormat();
    const { categoryLabels, originLabels } = useLedgerLabels();
    const runner = useCommandRunner();
    const lineLabel = `${originLabels[line.origin]}, ${categoryLabels[line.category]}, ${formatInstant(line.at)}`;
    return (
        <>
            <Button size='small' aria-label={format.fill(text.unlinkAria, { line: lineLabel })} disabled={runner.busy} onClick={() => runner.run(() => {
                command.workspaceId = Guid.parse(workspaceId) as never;
                command.secondaryKey = line.key;
                return command.execute();
            }, text.unlinkFailed)}>{text.unlink}</Button>
            {runner.error && <Typography variant='caption' color='error' component='div' role='alert'>{runner.error}</Typography>}
        </>
    );
};

/** Candidate duplicates across ledger sources. Nothing is merged until the user links a pair. */
export const ReconciliationPanel = ({ workspaceId, characters }: { workspaceId: string; characters: CharacterNames }) => {
    const { reconcile: text } = useTranslation(ledgerText);
    const format = useMessageFormat();
    const [result] = ViewForWorkspace.use({ workspaceId: workspaceId as never });
    const view = result.data;
    const ready = result.hasData && !!view?.candidates;

    return (
        <Paper variant='outlined' component='section' aria-labelledby='ledger-reconcile-title' sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Typography id='ledger-reconcile-title' variant='h2' component='h2'>{text.title}</Typography>
            <Typography variant='body2' color='text.secondary'>
                {format.fill(text.intro, { window: view ? format.fill(text.window, { hours: view.windowHours }) : text.noWindow })}
            </Typography>
            <QueryState isPerforming={result.isPerforming} hasData={ready} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
                {ready && (
                    <>
                        {view.candidates.length === 0 ? <Typography color='text.secondary'>{text.none}</Typography> : (
                            <TableContainer>
                                <Table size='small' aria-label={text.candidatesAria} sx={scrollTableSx}>
                                    <TableHead>
                                        <TableRow>{text.candidateHeadings.map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                                    </TableHead>
                                    <TableBody>
                                        {view.candidates.map(candidate => (
                                            <TableRow key={candidate.pairKey}>
                                                <TableCell>{formatSignedCopper(candidate.first.signedCopper, true)}</TableCell>
                                                <TableCell><LineSummary line={candidate.first} characters={characters} /></TableCell>
                                                <TableCell><LineSummary line={candidate.second} characters={characters} /></TableCell>
                                                <TableCell>{format.fill(text.minutes, { count: Math.round(candidate.apartSeconds / 60) })}</TableCell>
                                                <TableCell><CandidateActions workspaceId={workspaceId} first={candidate.first} second={candidate.second} /></TableCell>
                                            </TableRow>
                                        ))}
                                    </TableBody>
                                </Table>
                            </TableContainer>
                        )}
                        {view.links.length > 0 && (
                            <>
                                <Typography variant='h3' component='h3'>{text.linkedTitle}</Typography>
                                <TableContainer>
                                    <Table size='small' aria-label={text.linkedAria} sx={scrollTableSx}>
                                        <TableHead>
                                            <TableRow>{text.linkedHeadings.map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                                        </TableHead>
                                        <TableBody>
                                            {view.links.map(link => (
                                                <TableRow key={link.secondary.key}>
                                                    <TableCell>{link.primary ? <LineSummary line={link.primary} characters={characters} /> : text.noLongerRecorded}</TableCell>
                                                    <TableCell><LineSummary line={link.secondary} characters={characters} /></TableCell>
                                                    <TableCell>{formatInstant(link.linkedAt)}</TableCell>
                                                    <TableCell><UnlinkButton workspaceId={workspaceId} line={link.secondary} /></TableCell>
                                                </TableRow>
                                            ))}
                                        </TableBody>
                                    </Table>
                                </TableContainer>
                            </>
                        )}
                        {view.dismissedPairs > 0 && <Typography variant='caption' color='text.secondary'>{view.dismissedPairs} pairs dismissed as different movements.</Typography>}
                    </>
                )}
            </QueryState>
        </Paper>
    );
};
