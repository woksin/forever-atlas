// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { LedgerLine, StatementForWorkspace } from './Statement/Statement';
import { VoidLedgerEntry } from './Entries/Voiding/Voiding';
import { RecordEntryForm } from './Entries/Recording/RecordEntryForm';
import { CashDirection } from './CashDirection';
import { LedgerOrigin } from './LedgerOrigin';
import { LedgerLineStatus } from './LedgerLineStatus';
import { ReconciliationPanel } from './Reconciliation/Candidates/ReconciliationPanel';
import { GoldGoalsPanel } from '../Goals/Gold/GoldGoalsPanel';
import { GoldHistoryPanel } from '../Goals/Gold/History/GoldHistoryPanel';
import { TransferButton } from './Reconciliation/Transfers/TransferButton';
import { JournalatorEvidencePanel } from './Journalator/JournalatorEvidencePanel';
import { categoryLabels, originLabels, statusLabels } from './labels';
import { QueryState } from '../Design/QueryState';
import { useCharacterNames } from '../Farming/useCharacterNames';
import { FarmVendorFloorsInWorkspace } from '../Farming/Pricing/VendorFloors/VendorFloors';
import { LootVendorMinimumNote } from '../Farming/Pricing/VendorFloors/LootVendorMinimumNote';
import { useCharacterFilter } from '../Characters/Filter/useCharacterFilter';
import { CharacterFilterSelect } from '../Characters/Filter/CharacterFilterSelect';
import { useCommandRunner } from '../Farming/useCommandRunner';
import { formatInstant, formatOptionalCopper, formatSignedCopper } from '../Farming/money';

const Figure = ({ label, value, note }: { label: string; value: string; note?: ReactNode }) => (
    <Paper variant='outlined' sx={{ p: 1.5, minWidth: 190, flexGrow: 1 }}>
        <Typography variant='overline' color='text.secondary' component='div'>{label}</Typography>
        <Typography variant='h6' component='div'>{value}</Typography>
        {note && <Typography variant='caption' color='text.secondary' component='div'>{note}</Typography>}
    </Paper>
);

const VoidButton = ({ line }: { line: LedgerLine }) => {
    const [command] = VoidLedgerEntry.use();
    const runner = useCommandRunner();
    return (
        <>
            <Button size='small' disabled={runner.busy} onClick={() => runner.run(() => { command.entryId = line.originId as never; return command.execute(); }, 'The entry could not be voided.')}>Void</Button>
            {runner.error && <Typography variant='caption' color='error' component='div'>{runner.error}</Typography>}
        </>
    );
};

const SampleDataChip = ({ shown, totals = false }: { shown: boolean; totals?: boolean }) => {
    if (!shown) {
        return null;
    }

    return totals ? (
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
            <Chip size='small' variant='outlined' label='Sample data' />
            <Typography variant='caption' color='text.secondary'>Sample farm sessions are shown in the ledger but excluded from totals.</Typography>
        </Box>
    ) : <Chip size='small' variant='outlined' label='Sample data' sx={{ ml: 1 }} />;
};

const VendorFloorFigure = ({ workspaceId }: { workspaceId: string }) => {
    const [floors] = FarmVendorFloorsInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const minimum = floors.data?.account;
    return <QueryState {...floors}>
        {minimum && <Figure label='Unsold farm loot · vendor floor (minimum)' value={formatOptionalCopper(minimum.totalCopper)} note={<LootVendorMinimumNote minimum={minimum} />} />}
    </QueryState>;
};

const Ledger = ({ workspaceId }: { workspaceId: string }) => {
    const [result] = StatementForWorkspace.use({ workspaceId: workspaceId as never });
    const characters = useCharacterNames(workspaceId);
    const filter = useCharacterFilter(characters);
    const statement = result.data;
    const ready = result.hasData && !!statement?.account;
    const shownTotals = (statement?.perCharacter ?? []).filter(totals => !filter.characterId || totals.characterId?.toString() === filter.characterId);
    const shownLines = (statement?.lines ?? []).filter(line => !filter.characterId || line.characterId?.toString() === filter.characterId);

    return (
        <>
            <Alert severity='info'>
                The ledger holds realized cash only: entries you recorded, the coin, sales and costs of farm sessions, your manual market trades and the auction sales and purchases the addon read from your mailbox. Imported Journalator sales and purchases can count when they do not overlap with Atlas mail. A sale that was still pending in the mailbox is listed but not counted. A cash flow you link as a duplicate or mark as an internal transfer is listed but not counted. The estimated value of
                unsold farm loot is shown beside it and is never added to a realized total. It is not a reconciliation against your in-game gold.
            </Alert>
            <CharacterFilterSelect characters={characters} filter={filter} />
            {filter.characterId && <Typography variant='caption' color='text.secondary'>Account totals and categories cover the whole account. The per-character table and the cash flow lines are filtered.</Typography>}
            <QueryState isPerforming={result.isPerforming} hasData={ready} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
                {ready && (
                    <>
                        <SampleDataChip shown={statement.containsSampleData} totals />
                        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1.5 }} role='group' aria-label='Account totals'>
                            <Figure label='Realized income' value={formatSignedCopper(statement.account.incomeCopper)} />
                            <Figure label='Realized expenses' value={formatSignedCopper(statement.account.expenseCopper)} />
                            <Figure label='Realized net' value={formatSignedCopper(statement.account.netCopper, true)} />
                            <Figure
                                label='Unsold farm loot (estimate)'
                                value={formatOptionalCopper(statement.account.estimatedUnsoldLootCopper)}
                                note={<>Not realized. Synthetic reference prices.{statement.unpricedLootLines > 0 ? ` ${statement.unpricedLootLines} loot lines have no price and are left out.` : ''}</>} />
                            <VendorFloorFigure workspaceId={workspaceId} />
                        </Box>

                        <Paper variant='outlined' component='section' aria-labelledby='ledger-characters-title' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1 }}>
                            <Typography id='ledger-characters-title' variant='h2' component='h2'>Per character</Typography>
                            {shownTotals.length === 0 ? <Typography color='text.secondary'>No cash flows yet.</Typography> : (
                                <TableContainer>
                                    <Table size='small' aria-label='Totals per character'>
                                        <TableHead>
                                            <TableRow>{['Character', 'Income', 'Expenses', 'Realized net', 'Unsold loot (estimate)'].map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                                        </TableHead>
                                        <TableBody>
                                            {shownTotals.map(totals => (
                                                <TableRow key={totals.characterId?.toString() ?? 'account'}>
                                                    <TableCell>{characters.nameOf(totals.characterId)}</TableCell>
                                                    <TableCell>{formatSignedCopper(totals.incomeCopper)}</TableCell>
                                                    <TableCell>{formatSignedCopper(totals.expenseCopper)}</TableCell>
                                                    <TableCell>{formatSignedCopper(totals.netCopper, true)}</TableCell>
                                                    <TableCell>{formatOptionalCopper(totals.estimatedUnsoldLootCopper)}</TableCell>
                                                </TableRow>
                                            ))}
                                        </TableBody>
                                    </Table>
                                </TableContainer>
                            )}
                        </Paper>

                        {statement.byCategory.length > 0 && (
                            <Paper variant='outlined' component='section' aria-labelledby='ledger-categories-title' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1 }}>
                                <Typography id='ledger-categories-title' variant='h2' component='h2'>By category</Typography>
                                <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1 }}>
                                    {statement.byCategory.map(total => (
                                        <Chip
                                            key={`${total.category}:${total.direction}`}
                                            variant='outlined'
                                            color={total.direction === CashDirection.income ? 'success' : 'default'}
                                            label={`${categoryLabels[total.category]} ${formatSignedCopper(total.direction === CashDirection.income ? total.copper : -total.copper, true)} (${total.entries})`} />
                                    ))}
                                </Box>
                            </Paper>
                        )}

                        <Paper variant='outlined' component='section' aria-labelledby='ledger-lines-title' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1 }}>
                            <Typography id='ledger-lines-title' variant='h2' component='h2'>Realized cash flows</Typography>
                            {shownLines.length === 0 ? <Typography color='text.secondary'>Nothing recorded yet. Record an entry below or end a farm session.</Typography> : (
                                <TableContainer>
                                    <Table size='small' aria-label='Realized cash flows'>
                                        <TableHead>
                                            <TableRow>{['When', 'Character', 'Category', 'Description', 'Source', 'Amount', ''].map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                                        </TableHead>
                                        <TableBody>
                                            {shownLines.map(line => (
                                                <TableRow key={line.key}>
                                                    <TableCell>{formatInstant(line.at)}</TableCell>
                                                    <TableCell>{characters.nameOf(line.characterId)}</TableCell>
                                                    <TableCell>{categoryLabels[line.category]}</TableCell>
                                                    <TableCell>{line.description ?? ''}</TableCell>
                                                    <TableCell>
                                                        {originLabels[line.origin]}
                                                        <SampleDataChip shown={line.isSample} />
                                                        {line.status !== LedgerLineStatus.counted && (
                                                            <Box>
                                                                <Chip size='small' variant='outlined' label={statusLabels[line.status]} />
                                                                {line.provenance && <Typography variant='caption' color='text.secondary' component='div'>{line.provenance}</Typography>}
                                                            </Box>
                                                        )}
                                                    </TableCell>
                                                    <TableCell>{formatSignedCopper(line.signedCopper, true)}</TableCell>
                                                    <TableCell>
                                                        {line.origin === LedgerOrigin.manualEntry && <VoidButton line={line} />}
                                                        {line.status !== LedgerLineStatus.pending && <TransferButton workspaceId={workspaceId} line={line} />}
                                                    </TableCell>
                                                </TableRow>
                                            ))}
                                        </TableBody>
                                    </Table>
                                </TableContainer>
                            )}
                            {statement.totalLines > statement.lines.length && (
                                <Typography variant='caption' color='text.secondary'>Showing the newest {statement.lines.length} of {statement.totalLines}. Totals cover all counted non-sample entries.</Typography>
                            )}
                        </Paper>
                    </>
                )}
            </QueryState>
            <JournalatorEvidencePanel statement={statement} characterId={filter.characterId} characters={characters} />
            <GoldGoalsPanel workspaceId={workspaceId} characters={characters} />
            <GoldHistoryPanel workspaceId={workspaceId} characters={characters} />
            <ReconciliationPanel workspaceId={workspaceId} characters={characters} />
            <Paper variant='outlined' component='section' aria-labelledby='ledger-record-title' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                <Typography id='ledger-record-title' variant='h2' component='h2'>Record a cash flow</Typography>
                <RecordEntryForm workspaceId={workspaceId} characters={characters} />
            </Paper>
        </>
    );
};

export const LedgerPage = () => {
    const { selected, isLoading } = useSelectedWorkspace();
    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography variant='h1' component='h1'>Ledger</Typography>
            {selected
                ? <Ledger key={selected.id.toString()} workspaceId={selected.id.toString()} />
                : <Typography color='text.secondary'>{isLoading ? 'Loading…' : 'No workspace yet.'}</Typography>}
        </Box>
    );
};
