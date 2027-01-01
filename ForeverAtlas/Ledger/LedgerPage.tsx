// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useEffect, useRef, useState } from 'react';
import { useLocation } from 'react-router-dom';
import { AboutNumbers } from '../Design/AboutNumbers';
import { EmptyState } from '../Design/EmptyState';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { Button, Surface, Tabs } from '@cratis/components/Common';
import { Chip, Message, Tag } from '@cratis/components/Display';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { LedgerLine, LedgerStatement, StatementForWorkspace } from './Statement/Statement';
import { VoidLedgerEntry } from './Entries/Voiding/Voiding';
import { VoidButtonViewModel } from './Entries/Voiding/VoidButtonViewModel';
import { RecordEntryForm } from './Entries/Recording/RecordEntryForm';
import { formatRaidDate, GdkpLedgerPanel } from './Gdkp/Listing/GdkpLedgerPanel';
import { CashDirection } from './CashDirection';
import { LedgerOrigin } from './LedgerOrigin';
import { LedgerLineStatus } from './LedgerLineStatus';
import { ReconciliationPanel } from './Reconciliation/Candidates/ReconciliationPanel';
import { GoldDistributionPanel } from '../Goals/Gold/GoldDistributionPanel';
import { goldGoalsTitleId } from '../Goals/Gold/goldGoalsAnchor';
import { GoldGoalsPanel } from '../Goals/Gold/GoldGoalsPanel';
import { GoldHistoryPanel } from './GoldHistory/GoldHistoryPanel';
import { MoneyFlowPanel } from './Flow/MoneyFlowPanel';
import { moneyFlowText } from './Flow/moneyFlowText';
import { TransferButton } from './Reconciliation/Transfers/TransferButton';
import { JournalatorEvidencePanel } from './Journalator/JournalatorEvidencePanel';
import { designText } from '../Design/designText';
import { activeLedgerFilters } from './activeLedgerFilters';
import { ledgerText } from './ledgerText';
import { useLedgerLabels } from './useLedgerLabels';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { FoldedSection } from '../Design/FoldedSection';
import { FoldedPanel } from '../Design/Planning';
import { QueryState } from '../Design/QueryState';
import { useCharacterNames } from '../Farming/useCharacterNames';
import { FarmVendorFloorsInWorkspace } from '../Farming/Pricing/VendorFloors/VendorFloors';
import { LootVendorMinimumNote } from '../Farming/Pricing/VendorFloors/LootVendorMinimumNote';
import { useCharacterFilter } from '../Characters/Filter/useCharacterFilter';
import { CharacterFilterSelect } from '../Characters/Filter/CharacterFilterSelect';
import { RulesetFilterSelect } from '../Characters/Filter/RulesetFilterSelect';
import { formatInstant, formatOptionalCopper, formatSignedCopper } from '../Farming/money';
import { followAnchor } from '../Design/followAnchor';
import { useScrollToAnchor } from '../Design/useScrollToAnchor';
import { NativeCardTable } from '../Design/NativeCardTable';
import { useBreakpointDown } from '../Design/useMediaQuery';
import { LedgerDownloadHeading } from './LedgerDownloadHeading';
import { RowPageControls, RowWindowFooter, usePageOffset, VirtualTableBody } from '../Design/RowWindow';
import { TableId } from '../Layout/TablePreferences/TableId';
import { TablePreferenceControls } from '../Layout/TablePreferences/TablePreferenceControls';
import { useTablePreferences } from '../Layout/TablePreferences/useTablePreferences';
import './Ledger.css';

const Figure = ({ label, value, note }: { label: string; value: string; note?: ReactNode }) => (
    <Surface className='ledger-figure'>
        <div className='ledger-figure__label'>{label}</div>
        <div className='ledger-figure__value'>{value}</div>
        {note && <div className='ledger-figure__note'>{note}</div>}
    </Surface>
);

const VoidButton = withViewModel<VoidButtonViewModel, { line: LedgerLine }>(VoidButtonViewModel, ({ viewModel: voiding, props: { line } }) => {
    const { page: text } = useTranslation(ledgerText);
    const [command] = VoidLedgerEntry.use();
    const error = voiding.feedback.errors.join(' ');
    return (
        <>
            <Button size='small' variant='ghost' disabled={voiding.feedback.busy} onClick={() => voiding.voidEntry(command, line, text.voidFailed)}>{text.voidAction}</Button>
            {error && <div className='ledger-caption ledger-caption--error'>{error}</div>}
        </>
    );
});

const SampleDataChip = ({ shown, totals = false }: { shown: boolean; totals?: boolean }) => {
    const { page: text } = useTranslation(ledgerText);
    if (!shown) {
        return null;
    }

    return totals ? (
        <div className='ledger-sample'>
            <Chip label={text.sampleData} />
            <span className='ledger-caption ledger-caption--secondary'>{text.sampleNote}</span>
        </div>
    ) : <Chip label={text.sampleData} className='ledger-chip--inline' />;
};

const VendorFloorFigure = ({ workspaceId }: { workspaceId: string }) => {
    const { evidence } = useTranslation(designText);
    const { page: text } = useTranslation(ledgerText);
    const format = useMessageFormat();
    const [floors] = FarmVendorFloorsInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const minimum = floors.data?.account;
    return <QueryState {...floors} hasData={floors.hasData}>
        {minimum && <Figure label={text.vendorFloorFigure} value={formatOptionalCopper(minimum.totalCopper, evidence.unknown, format.locale)} note={<LootVendorMinimumNote minimum={minimum} />} />}
    </QueryState>;
};

const Ledger = ({ workspaceId }: { workspaceId: string }) => {
    const { evidence } = useTranslation(designText);
    const { page: text, record } = useTranslation(ledgerText);
    const { categoryLabels, originLabels, statusLabels } = useLedgerLabels();
    const format = useMessageFormat();
    const signed = (copper: number, alwaysSign = false) => formatSignedCopper(copper, alwaysSign, format.locale);
    const optional = (copper: number | undefined | null) => formatOptionalCopper(copper, evidence.unknown, format.locale);
    const [ruleset, setRuleset] = useState<string>();
    const characters = useCharacterNames(workspaceId);
    const filter = useCharacterFilter(characters);
    const [filterChoice, setFilterChoice] = useState<boolean>();
    const filterCount = activeLedgerFilters(ruleset, filter.characterId);
    const table = useTablePreferences(workspaceId, TableId.LedgerStatement);
    const { sortBy, direction, rowLimit } = table.preferences;
    const scope = JSON.stringify([table.scope, ruleset, filter.characterId, sortBy, direction, rowLimit, format.locale]);
    const [offset, setOffset] = usePageOffset(scope);
    const viewport = useRef<HTMLDivElement>(null);
    const categoryOrder = sortBy === 'category' ? Object.entries(categoryLabels)
        .sort(([, left], [, right]) => left.localeCompare(right, format.locale)).map(([category]) => category).join(',') : undefined;
    const [result] = StatementForWorkspace.use({
        workspaceId: workspaceId as never, ruleset, offset, limit: rowLimit, orderBy: sortBy, descending: direction === 'desc',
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
    const phone = useBreakpointDown('sm');
    const pageScope = `${scope}:${offset}`;
    const [expandedPage, setExpandedPage] = useState<string>();
    const shownLines = !phone || expandedPage === pageScope ? lines : lines.slice(0, 5);

    const renderFlowRow = (line: LedgerLine, key: string) => (
        <tr key={key} data-window-row={key}>
            <td>{line.origin === LedgerOrigin.gdkp ? formatRaidDate(line.at, format.locale) : formatInstant(line.at, evidence.unknown, format.locale)}</td>
            {table.isVisible('character') && <td>
                {characters.nameOf(line.characterId)}
                {line.aliasOrigin && <div className='ledger-caption ledger-caption--secondary'>
                    {format.fill(record.aliasOrigin, { name: line.aliasOrigin })}
                </div>}
            </td>}
            {table.isVisible('category') && <td className='native-card-table__title'>{categoryLabels[line.category]}</td>}
            {table.isVisible('description') && <td>{line.description ?? ''}</td>}
            <td>
                {originLabels[line.origin]}
                <SampleDataChip shown={line.isSample} />
                {line.status !== LedgerLineStatus.counted && (
                    <div>
                        <Chip label={statusLabels[line.status]} />
                        {line.provenance && <div className='ledger-caption ledger-caption--secondary'>{line.provenance}</div>}
                    </div>
                )}
            </td>
            {table.isVisible('amount') && <td className='ledger-table__gold'>{signed(line.signedCopper, true)}</td>}
            <td>
                {line.origin === LedgerOrigin.manualEntry && <VoidButton line={line} />}
                {![LedgerOrigin.gdkp, LedgerOrigin.groupSplit, LedgerOrigin.ownMailTransfer].includes(line.origin) && line.status !== LedgerLineStatus.pending && <TransferButton workspaceId={workspaceId} line={line} />}
            </td>
        </tr>
    );

    return (
        <>
            <div role='alert'><Message severity='info' text={text.intro} live={false} /></div>
            <AboutNumbers>{text.introDetails}</AboutNumbers>
            <FoldedSection level='h2' choice={filterChoice} onChoose={setFilterChoice} title={<>
                {text.filters}{filterCount > 0 && <>{' '}<Tag severity='info'
                    value={format.fill(text.activeFilters, { count: format.number(filterCount) })} /></>}
            </>}>
                <div className='ledger-toolbar'>
                    <RulesetFilterSelect ruleset={ruleset} set={setRuleset} />
                    <CharacterFilterSelect characters={characters} filter={filter} />
                </div>
                {ruleset && <span className='ledger-caption ledger-caption--secondary'>{text.rulesetFilterNote}</span>}
                {filter.characterId && <span className='ledger-caption ledger-caption--secondary'>{ruleset ? text.combinedFilterNote : text.filterNote}</span>}
            </FoldedSection>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={ready} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
                {ready && (
                    <>
                        <SampleDataChip shown={statement.containsSampleData} totals />
                        <div className='ledger-figures' role='group' aria-label={ruleset ? text.rulesetTotals : text.accountTotals}>
                            <Figure label={text.realizedIncome} value={signed(statement.account.incomeCopper)} />
                            <Figure label={text.realizedExpenses} value={signed(statement.account.expenseCopper)} />
                            <Figure label={text.realizedNet} value={signed(statement.account.netCopper, true)} />
                            <Figure
                                label={text.unsoldLoot}
                                value={optional(statement.account.estimatedUnsoldLootCopper)}
                                note={<>{text.unsoldNote}{statement.unpricedLootLines > 0 ? format.fill(text.unpricedLines, { count: statement.unpricedLootLines }) : ''}</>} />
                            {!ruleset && <VendorFloorFigure workspaceId={workspaceId} />}
                        </div>

                        <Surface as='section' className='ledger-panel' aria-labelledby='ledger-characters-title'>
                            <h2 id='ledger-characters-title' className='ledger-heading'>{text.perCharacter}</h2>
                            {shownTotals.length === 0 ? <p className='ledger-text ledger-text--secondary'>{text.noCashFlows}</p> : (
                                <NativeCardTable layout='brief' aria-label={text.totalsAria}>
                                    <thead>
                                        <tr>{text.totalsHeadings.map(h => <th scope='col' key={h}>{h}</th>)}</tr>
                                    </thead>
                                    <tbody>
                                        {shownTotals.map(totals => (
                                            <tr key={totals.characterId?.toString() ?? 'account'}>
                                                <td className='native-card-table__title'>{characters.nameOf(totals.characterId)}</td>
                                                <td className='ledger-table__gold'>{signed(totals.incomeCopper)}</td>
                                                <td className='ledger-table__gold'>{signed(totals.expenseCopper)}</td>
                                                <td className='ledger-table__gold'>{signed(totals.netCopper, true)}</td>
                                                <td className='ledger-table__gold'>{optional(totals.estimatedUnsoldLootCopper)}</td>
                                            </tr>
                                        ))}
                                    </tbody>
                                </NativeCardTable>
                            )}
                        </Surface>

                        {statement.byCategory.length > 0 && (
                            <Surface as='section' className='ledger-panel' aria-labelledby='ledger-categories-title'>
                                <h2 id='ledger-categories-title' className='ledger-heading'>{text.byCategory}</h2>
                                <div className='ledger-chips'>
                                    {statement.byCategory.map(total => (
                                        <Chip
                                            key={`${total.category}:${total.direction}`}
                                            className={total.direction === CashDirection.income ? 'ledger-chip--income' : undefined}
                                            label={`${categoryLabels[total.category]} ${signed(total.direction === CashDirection.income ? total.copper : -total.copper, true)} (${total.entries})`} />
                                    ))}
                                </div>
                            </Surface>
                        )}

                        <Surface as='section' className='ledger-panel' aria-labelledby='ledger-lines-title'>
                            <LedgerDownloadHeading workspaceId={workspaceId} characterId={filter.characterId} ruleset={ruleset} />
                            <TablePreferenceControls table={table} headings={text.flowHeadings} />
                            {current && lines.length === 0 ? <p className='ledger-text ledger-text--secondary'>{text.nothingRecorded}</p> : (
                                <NativeCardTable layout='brief' observeRows density='compact' aria-label={text.realizedFlows}
                                    regionRef={phone ? undefined : viewport} regionClassName='ledger-flows-viewport' regionBusy={!current}>
                                        <thead>
                                            <tr>{table.definition.columnIds.map((id, index) => table.isVisible(id) && (
                                                <th scope='col' key={id} aria-sort={sortBy === id ? (direction === 'desc' ? 'descending' : 'ascending') : undefined}>{text.flowHeadings[index]}</th>
                                            ))}</tr>
                                        </thead>
                                        {phone ? <tbody>{shownLines.map(line => renderFlowRow(line, line.key))}</tbody> :
                                            <VirtualTableBody rows={lines} scope={pageScope} viewport={viewport}
                                                columns={table.preferences.visibleColumns.length} rowKey={line => line.key} renderRow={renderFlowRow} />}
                                    </NativeCardTable>
                            )}
                            {phone && <RowWindowFooter rows={{ shown: shownLines, total: lines.length, showMore: () => setExpandedPage(pageScope) }} />}
                            <RowPageControls offset={offset} limit={rowLimit} count={lines.length} total={current?.totalLines}
                                hasNext={!!current && offset + lines.length < current.totalLines} ready={!!current} setOffset={setOffset} />
                        </Surface>
                    </>
                )}
            </QueryState>
            <JournalatorEvidencePanel statement={statement} characterId={filter.characterId} characters={characters} />
            <GdkpLedgerPanel workspaceId={workspaceId} characters={characters} characterId={characters.options.some(option => option.id === filter.characterId) ? filter.characterId : undefined} />
            <GoldGoalsPanel workspaceId={workspaceId} characters={characters} />
            <GoldDistributionPanel workspaceId={workspaceId} />
            <GoldHistoryPanel workspaceId={workspaceId} ruleset={ruleset} folded />
            <ReconciliationPanel workspaceId={workspaceId} characters={characters} />
            <FoldedPanel title={text.recordTitle}>
                <RecordEntryForm workspaceId={workspaceId} characters={characters} />
            </FoldedPanel>
        </>
    );
};

const LedgerViews = ({ workspaceId }: { workspaceId: Guid }) => {
    useScrollToAnchor();
    const text = useTranslation(moneyFlowText);
    const { hash, search, key } = useLocation();
    const [tab, setTab] = useState('statement');
    useEffect(() => {
        const targetsGoldGoals = hash === `#${goldGoalsTitleId}` || (!hash && new URLSearchParams(search).has('goal'));
        if (!targetsGoldGoals) return;
        setTab('statement');
        if (!hash) return followAnchor(goldGoalsTitleId);
    }, [hash, key, search]);
    return <Tabs className='ledger-views' aria-label={text.views} value={tab} onChange={setTab} tabs={[
        { id: 'statement', label: text.statement, content: <Ledger workspaceId={workspaceId.toString()} /> },
        { id: 'flow', label: text.tab, content: <MoneyFlowPanel workspaceId={workspaceId} /> },
    ]} />;
};

export const LedgerPage = () => {
    const { page: text } = useTranslation(ledgerText);
    const { selected, isLoading } = useSelectedWorkspace();
    return (
        <section className='ledger-page'>
            <h1 className='ledger-page__title'>{text.title}</h1>
            {selected
                ? <LedgerViews key={selected.id.toString()} workspaceId={selected.id} />
                : isLoading ? <p className='ledger-text ledger-text--secondary'>{text.loading}</p> : <EmptyState reason='noImport' section='ledger' message={text.noWorkspace} />}
        </section>
    );
};
