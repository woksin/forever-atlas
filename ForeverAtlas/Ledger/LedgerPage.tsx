// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useEffect, useRef, useState } from 'react';
import { EmptyState } from '../Design/EmptyState';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, Chip, Paper, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { LedgerLine, LedgerStatement, StatementForWorkspace } from './Statement/Statement';
import { VoidLedgerEntry } from './Entries/Voiding/Voiding';
import { RecordEntryForm } from './Entries/Recording/RecordEntryForm';
import { formatRaidDate, GdkpLedgerPanel } from './Gdkp/Listing/GdkpLedgerPanel';
import { CashDirection } from './CashDirection';
import { LedgerOrigin } from './LedgerOrigin';
import { LedgerLineStatus } from './LedgerLineStatus';
import { ReconciliationPanel } from './Reconciliation/Candidates/ReconciliationPanel';
import { GoldDistributionPanel } from '../Goals/Gold/GoldDistributionPanel';
import { GoldGoalsPanel } from '../Goals/Gold/GoldGoalsPanel';
import { GoldHistoryPanel } from './GoldHistory/GoldHistoryPanel';
import { TransferButton } from './Reconciliation/Transfers/TransferButton';
import { JournalatorEvidencePanel } from './Journalator/JournalatorEvidencePanel';
import { designText } from '../Design/designText';
import { ledgerText } from './ledgerText';
import { useLedgerLabels } from './useLedgerLabels';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { QueryState } from '../Design/QueryState';
import { useCharacterNames } from '../Farming/useCharacterNames';
import { FarmVendorFloorsInWorkspace } from '../Farming/Pricing/VendorFloors/VendorFloors';
import { LootVendorMinimumNote } from '../Farming/Pricing/VendorFloors/LootVendorMinimumNote';
import { useCharacterFilter } from '../Characters/Filter/useCharacterFilter';
import { CharacterFilterSelect } from '../Characters/Filter/CharacterFilterSelect';
import { RulesetFilterSelect } from '../Characters/Filter/RulesetFilterSelect';
import { useCommandRunner } from '../Farming/useCommandRunner';
import { formatInstant, formatOptionalCopper, formatSignedCopper } from '../Farming/money';
import { panelPadding } from '../Design/responsive';
import { CardTable } from '../Design/CardTable';
import { LedgerDownloadHeading } from './LedgerDownloadHeading';
import { RowPageControls, rowViewportSx, usePageOffset, VirtualTableBody } from '../Design/RowWindow';
import { TableId } from '../Layout/TablePreferences/TableId';
import { TablePreferenceControls } from '../Layout/TablePreferences/TablePreferenceControls';
import { useTablePreferences } from '../Layout/TablePreferences/useTablePreferences';

const Figure = ({ label, value, note }: { label: string; value: string; note?: ReactNode }) => (
    <Paper variant='outlined' sx={{ p: 1.5, minWidth: 190, flexGrow: 1 }}>
        <Typography variant='overline' color='text.secondary' component='div'>{label}</Typography>
        <Typography variant='h6' component='div'>{value}</Typography>
        {note && <Typography variant='caption' color='text.secondary' component='div'>{note}</Typography>}
    </Paper>
);

const VoidButton = ({ line }: { line: LedgerLine }) => {
    const { page: text } = useTranslation(ledgerText);
    const [command] = VoidLedgerEntry.use();
    const runner = useCommandRunner();
    return (
        <>
            <Button size='small' disabled={runner.busy} onClick={() => runner.run(() => { command.entryId = line.originId as never; return command.execute(); }, text.voidFailed)}>{text.voidAction}</Button>
            {runner.error && <Typography variant='caption' color='error' component='div'>{runner.error}</Typography>}
        </>
    );
};

const SampleDataChip = ({ shown, totals = false }: { shown: boolean; totals?: boolean }) => {
    const { page: text } = useTranslation(ledgerText);
    if (!shown) {
        return null;
    }

    return totals ? (
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
            <Chip size='small' variant='outlined' label={text.sampleData} />
            <Typography variant='caption' color='text.secondary'>{text.sampleNote}</Typography>
        </Box>
    ) : <Chip size='small' variant='outlined' label={text.sampleData} sx={{ ml: 1 }} />;
};

const VendorFloorFigure = ({ workspaceId }: { workspaceId: string }) => {
    const { evidence } = useTranslation(designText);
    const { page: text } = useTranslation(ledgerText);
    const format = useMessageFormat();
    const [floors] = FarmVendorFloorsInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const minimum = floors.data?.account;
    return <QueryState {...floors}>
        {minimum && <Figure label={text.vendorFloorFigure} value={formatOptionalCopper(minimum.totalCopper, evidence.unknown, format.locale)} note={<LootVendorMinimumNote minimum={minimum} />} />}
    </QueryState>;
};

const Ledger = ({ workspaceId }: { workspaceId: string }) => {
    const { evidence } = useTranslation(designText);
    const { page: text } = useTranslation(ledgerText);
    const { categoryLabels, originLabels, statusLabels } = useLedgerLabels();
    const format = useMessageFormat();
    const signed = (copper: number, alwaysSign = false) => formatSignedCopper(copper, alwaysSign, format.locale);
    const optional = (copper: number | undefined | null) => formatOptionalCopper(copper, evidence.unknown, format.locale);
    const [ruleset, setRuleset] = useState<string>();
    const characters = useCharacterNames(workspaceId);
    const filter = useCharacterFilter(characters);
    const table = useTablePreferences(workspaceId, TableId.LedgerStatement);
    const { sortBy, direction, rowLimit } = table.preferences;
    const scope = JSON.stringify([table.scope, ruleset, filter.characterId, sortBy, direction, rowLimit, format.locale]);
    const [offset, setOffset] = usePageOffset(scope);
    const viewport = useRef<HTMLDivElement>(null);
    const categoryOrder = sortBy === 'category' ? Object.entries(categoryLabels)
        .sort(([, left], [, right]) => left.localeCompare(right, format.locale)).map(([category]) => category).join(',') : undefined;
    const [result] = StatementForWorkspace.use({
        workspaceId: workspaceId as never, ruleset, offset, limit: rowLimit, sortBy, descending: direction === 'desc',
        characterId: filter.characterId && characters.options.some(character => character.id === filter.characterId)
            ? Guid.parse(filter.characterId) : undefined, categoryOrder, locale: format.locale,
    });
    const current = result.isAuthorized && result.isSuccess && result.hasData && result.data?.offset === offset ? result.data : undefined;
    // Keep figures and statement controls in place across page requests, but not across ruleset/workspace changes.
    const totalsScope = JSON.stringify([workspaceId, ruleset]);
    const previous = useRef<{ scope: string; data: LedgerStatement }>(null);
    useEffect(() => {
        if (current) previous.current = { scope: totalsScope, data: current };
    }, [current, totalsScope]);
    const statement = current ?? (result.isPerforming && previous.current?.scope === totalsScope ? previous.current.data : undefined);
    const ready = !!statement?.account;
    const shownTotals = (statement?.perCharacter ?? []).filter(totals => !filter.characterId || totals.characterId?.toString() === filter.characterId);
    const lines = current?.lines ?? [];

    return (
        <>
            <Alert severity='info'>{text.intro}</Alert>
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1.5, alignItems: 'center' }}>
                <RulesetFilterSelect ruleset={ruleset} set={setRuleset} />
                <CharacterFilterSelect characters={characters} filter={filter} />
            </Box>
            {ruleset && <Typography variant='caption' color='text.secondary'>{text.rulesetFilterNote}</Typography>}
            {filter.characterId && <Typography variant='caption' color='text.secondary'>{ruleset ? text.combinedFilterNote : text.filterNote}</Typography>}
            <QueryState isPerforming={result.isPerforming} hasData={ready} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
                {ready && (
                    <>
                        <SampleDataChip shown={statement.containsSampleData} totals />
                        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1.5 }} role='group' aria-label={ruleset ? text.rulesetTotals : text.accountTotals}>
                            <Figure label={text.realizedIncome} value={signed(statement.account.incomeCopper)} />
                            <Figure label={text.realizedExpenses} value={signed(statement.account.expenseCopper)} />
                            <Figure label={text.realizedNet} value={signed(statement.account.netCopper, true)} />
                            <Figure
                                label={text.unsoldLoot}
                                value={optional(statement.account.estimatedUnsoldLootCopper)}
                                note={<>{text.unsoldNote}{statement.unpricedLootLines > 0 ? format.fill(text.unpricedLines, { count: statement.unpricedLootLines }) : ''}</>} />
                            {!ruleset && <VendorFloorFigure workspaceId={workspaceId} />}
                        </Box>

                        <Paper variant='outlined' component='section' aria-labelledby='ledger-characters-title' sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1 }}>
                            <Typography id='ledger-characters-title' variant='h2' component='h2'>{text.perCharacter}</Typography>
                            {shownTotals.length === 0 ? <Typography color='text.secondary'>{text.noCashFlows}</Typography> : (
                                <TableContainer>
                                    <CardTable size='small' aria-label={text.totalsAria}>
                                        <TableHead>
                                            <TableRow>{text.totalsHeadings.map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                                        </TableHead>
                                        <TableBody>
                                            {shownTotals.map(totals => (
                                                <TableRow key={totals.characterId?.toString() ?? 'account'}>
                                                    <TableCell>{characters.nameOf(totals.characterId)}</TableCell>
                                                    <TableCell>{signed(totals.incomeCopper)}</TableCell>
                                                    <TableCell>{signed(totals.expenseCopper)}</TableCell>
                                                    <TableCell>{signed(totals.netCopper, true)}</TableCell>
                                                    <TableCell>{optional(totals.estimatedUnsoldLootCopper)}</TableCell>
                                                </TableRow>
                                            ))}
                                        </TableBody>
                                    </CardTable>
                                </TableContainer>
                            )}
                        </Paper>

                        {statement.byCategory.length > 0 && (
                            <Paper variant='outlined' component='section' aria-labelledby='ledger-categories-title' sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1 }}>
                                <Typography id='ledger-categories-title' variant='h2' component='h2'>{text.byCategory}</Typography>
                                <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1 }}>
                                    {statement.byCategory.map(total => (
                                        <Chip
                                            key={`${total.category}:${total.direction}`}
                                            variant='outlined'
                                            color={total.direction === CashDirection.income ? 'success' : 'default'}
                                            label={`${categoryLabels[total.category]} ${signed(total.direction === CashDirection.income ? total.copper : -total.copper, true)} (${total.entries})`} />
                                    ))}
                                </Box>
                            </Paper>
                        )}

                        <Paper variant='outlined' component='section' aria-labelledby='ledger-lines-title' sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1 }}>
                            <LedgerDownloadHeading workspaceId={workspaceId} characterId={filter.characterId} ruleset={ruleset} />
                            <TablePreferenceControls table={table} headings={text.flowHeadings} />
                            {current && lines.length === 0 ? <Typography color='text.secondary'>{text.nothingRecorded}</Typography> : (
                                <TableContainer ref={viewport} tabIndex={0} sx={rowViewportSx} aria-busy={!current}>
                                    <CardTable observeRows size='small' aria-label={text.realizedFlows}>
                                        <TableHead>
                                            <TableRow>{table.definition.columnIds.map((id, index) => table.isVisible(id) && (
                                                <TableCell key={id} sortDirection={sortBy === id ? direction : false}>{text.flowHeadings[index]}</TableCell>
                                            ))}</TableRow>
                                        </TableHead>
                                        <VirtualTableBody rows={lines} scope={`${scope}:${offset}`} viewport={viewport}
                                            columns={table.preferences.visibleColumns.length} rowKey={line => line.key}
                                            renderRow={(line, key) => (
                                                <TableRow data-window-row={key}>
                                                    <TableCell>{line.origin === LedgerOrigin.gdkp ? formatRaidDate(line.at, format.locale) : formatInstant(line.at, evidence.unknown, format.locale)}</TableCell>
                                                    {table.isVisible('character') && <TableCell>
                                                        {characters.nameOf(line.characterId)}
                                                        {line.aliasOrigin && <Typography component='div' variant='caption' color='text.secondary'>
                                                            {format.fill(text.aliasOrigin, { name: line.aliasOrigin })}
                                                        </Typography>}
                                                    </TableCell>}
                                                    {table.isVisible('category') && <TableCell>{categoryLabels[line.category]}</TableCell>}
                                                    {table.isVisible('description') && <TableCell>{line.description ?? ''}</TableCell>}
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
                                                    {table.isVisible('amount') && <TableCell>{signed(line.signedCopper, true)}</TableCell>}
                                                    <TableCell>
                                                        {line.origin === LedgerOrigin.manualEntry && <VoidButton line={line} />}
                                                        {![LedgerOrigin.gdkp, LedgerOrigin.ownMailTransfer].includes(line.origin) && line.status !== LedgerLineStatus.pending && <TransferButton workspaceId={workspaceId} line={line} />}
                                                    </TableCell>
                                                </TableRow>
                                            )}
                                        />
                                    </CardTable>
                                </TableContainer>
                            )}
                            <RowPageControls offset={offset} limit={rowLimit} count={lines.length} total={current?.totalLines}
                                hasNext={!!current && offset + lines.length < current.totalLines} ready={!!current} setOffset={setOffset} />
                        </Paper>
                    </>
                )}
            </QueryState>
            <JournalatorEvidencePanel statement={statement} characterId={filter.characterId} characters={characters} />
            <GdkpLedgerPanel workspaceId={workspaceId} characters={characters} characterId={characters.options.some(option => option.id === filter.characterId) ? filter.characterId : undefined} />
            <GoldGoalsPanel workspaceId={workspaceId} characters={characters} />
            <GoldDistributionPanel workspaceId={workspaceId} />
            <GoldHistoryPanel workspaceId={workspaceId} ruleset={ruleset} />
            <ReconciliationPanel workspaceId={workspaceId} characters={characters} />
            <Paper variant='outlined' component='section' aria-labelledby='ledger-record-title' sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                <Typography id='ledger-record-title' variant='h2' component='h2'>{text.recordTitle}</Typography>
                <RecordEntryForm workspaceId={workspaceId} characters={characters} />
            </Paper>
        </>
    );
};

export const LedgerPage = () => {
    const { page: text } = useTranslation(ledgerText);
    const { selected, isLoading } = useSelectedWorkspace();
    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography variant='h1' component='h1'>{text.title}</Typography>
            {selected
                ? <Ledger key={selected.id.toString()} workspaceId={selected.id.toString()} />
                : isLoading ? <Typography color='text.secondary'>{text.loading}</Typography> : <EmptyState reason='noImport' section='ledger' message={text.noWorkspace} />}
        </Box>
    );
};
