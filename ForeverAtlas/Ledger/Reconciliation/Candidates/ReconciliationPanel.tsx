// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Button, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { LedgerLine } from '../../Statement/Statement';
import { ViewForWorkspace } from './Candidates';
import { LinkCashFlows, UnlinkCashFlows } from '../Linking/Linking';
import { DismissDuplicateCandidate } from '../Dismissing/Dismissing';
import { categoryLabels, originLabels } from '../../labels';
import { QueryState } from '../../../Design/QueryState';
import { CharacterNames } from '../../../Farming/useCharacterNames';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { formatInstant, formatSignedCopper } from '../../../Farming/money';

const LineSummary = ({ line, characters }: { line: LedgerLine; characters: CharacterNames }) => (
    <Box>
        <Typography variant='body2'>{originLabels[line.origin]}: {categoryLabels[line.category]}</Typography>
        <Typography variant='caption' color='text.secondary' component='div'>
            {formatInstant(line.at)} · {characters.nameOf(line.characterId)}{line.description ? ` · ${line.description}` : ''}
        </Typography>
    </Box>
);

const CandidateActions = ({ workspaceId, first, second }: { workspaceId: string; first: LedgerLine; second: LedgerLine }) => {
    const [link] = LinkCashFlows.use();
    const [dismiss] = DismissDuplicateCandidate.use();
    const runner = useCommandRunner();
    // The user chooses which record stays counted; the other is excluded and keeps its provenance.
    const keep = (primary: LedgerLine, secondary: LedgerLine) => runner.run(() => {
        link.workspaceId = Guid.parse(workspaceId) as never;
        link.primaryKey = primary.key;
        link.secondaryKey = secondary.key;
        return link.execute();
    }, 'The cash flows could not be linked.');
    return (
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 0.5 }}>
            <Button size='small' disabled={runner.busy} onClick={() => keep(first, second)}>Same: keep first</Button>
            <Button size='small' disabled={runner.busy} onClick={() => keep(second, first)}>Same: keep second</Button>
            <Button size='small' disabled={runner.busy} onClick={() => runner.run(() => {
                dismiss.workspaceId = Guid.parse(workspaceId) as never;
                dismiss.firstKey = first.key;
                dismiss.secondKey = second.key;
                return dismiss.execute();
            }, 'The candidate could not be dismissed.')}>Different movements</Button>
            {runner.error && <Typography variant='caption' color='error' component='div'>{runner.error}</Typography>}
        </Box>
    );
};

const UnlinkButton = ({ workspaceId, line }: { workspaceId: string; line: LedgerLine }) => {
    const [command] = UnlinkCashFlows.use();
    const runner = useCommandRunner();
    return (
        <>
            <Button size='small' disabled={runner.busy} onClick={() => runner.run(() => {
                command.workspaceId = Guid.parse(workspaceId) as never;
                command.secondaryKey = line.key;
                return command.execute();
            }, 'The cash flows could not be unlinked.')}>Unlink</Button>
            {runner.error && <Typography variant='caption' color='error' component='div'>{runner.error}</Typography>}
        </>
    );
};

/** Candidate duplicates across ledger sources. Nothing is merged until the user links a pair. */
export const ReconciliationPanel = ({ workspaceId, characters }: { workspaceId: string; characters: CharacterNames }) => {
    const [result] = ViewForWorkspace.use({ workspaceId: workspaceId as never });
    const view = result.data;
    const ready = result.hasData && !!view?.candidates;

    return (
        <Paper variant='outlined' component='section' aria-labelledby='ledger-reconcile-title' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Typography id='ledger-reconcile-title' variant='h2' component='h2'>Reconcile duplicates</Typography>
            <Typography variant='body2' color='text.secondary'>
                The same cash can be recorded twice, for example a sale you noted by hand and the same sale in a farm session, a market trade or an auction invoice from your mailbox.
                Pairs below have the same direction and amount, a matching character (a line without one can match any) and are within
                {view ? ` ${view.windowHours} hours` : ' a bounded time window'} of each other. Nothing is merged for you: link a pair to count it once, or say they are different.
            </Typography>
            <QueryState isPerforming={result.isPerforming} hasData={ready} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
                {ready && (
                    <>
                        {view.candidates.length === 0 ? <Typography color='text.secondary'>No candidate duplicates.</Typography> : (
                            <TableContainer>
                                <Table size='small' aria-label='Candidate duplicates'>
                                    <TableHead>
                                        <TableRow>{['Amount', 'First', 'Second', 'Apart', ''].map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                                    </TableHead>
                                    <TableBody>
                                        {view.candidates.map(candidate => (
                                            <TableRow key={candidate.pairKey}>
                                                <TableCell>{formatSignedCopper(candidate.first.signedCopper, true)}</TableCell>
                                                <TableCell><LineSummary line={candidate.first} characters={characters} /></TableCell>
                                                <TableCell><LineSummary line={candidate.second} characters={characters} /></TableCell>
                                                <TableCell>{Math.round(candidate.apartSeconds / 60)} min</TableCell>
                                                <TableCell><CandidateActions workspaceId={workspaceId} first={candidate.first} second={candidate.second} /></TableCell>
                                            </TableRow>
                                        ))}
                                    </TableBody>
                                </Table>
                            </TableContainer>
                        )}
                        {view.links.length > 0 && (
                            <>
                                <Typography variant='h3' component='h3'>Linked as the same cash movement</Typography>
                                <TableContainer>
                                    <Table size='small' aria-label='Linked cash flows'>
                                        <TableHead>
                                            <TableRow>{['Counted', 'Excluded duplicate', 'Linked', ''].map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                                        </TableHead>
                                        <TableBody>
                                            {view.links.map(link => (
                                                <TableRow key={link.secondary.key}>
                                                    <TableCell>{link.primary ? <LineSummary line={link.primary} characters={characters} /> : 'No longer recorded; the duplicate is counted again.'}</TableCell>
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
