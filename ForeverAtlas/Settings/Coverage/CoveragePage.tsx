// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { assessEvidenceAge, evidenceAgeMarkers } from '../../Design/evidence';
import { useEvidenceAgeLimits } from '../../Design/EvidenceAgeContext';
import { useEffect, useMemo, useState } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Box, Button, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { AddonCostReport } from './AddonCostReport';
import { ApiCapabilityProbe } from './ApiCapabilityProbe';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CharactersInWorkspace, CharacterDirectoryEntry } from '../../Characters/Roster/Directory/Directory';
import { CharacterById, type CharacterDetail } from '../../Characters/Roster/Detail/Detail';
import { SectionCompleteness } from '../../Accounts/Import/SectionCompleteness';
import { CharacterForeverProgression, ForeverProgressionForCharacter } from '../../Progression/ForeverMechanics/Observing/Observing';
import { TalentsForCharacter } from '../../Characters/Talents/Observing/TalentsQuery';
import { ImportHistory } from '../../Accounts/Import/History/History';
import { CoverageImportDiff } from '../../Accounts/Import/Diff/ImportDiffPanel';
import { ObservedLockoutsInWorkspace } from '../../Agenda/Lockouts/Observing/Observing';
import { QuestJournalForCharacter } from '../../Progression/Quests/Journal/Journal';
import { ReputationStateForCharacter } from '../../Progression/Reputation/Progress/Progress';
import { AllSourceHealth } from '../../Market/Sources/Health/Health';
import { MatrixForWorkspace } from '../../Professions/Matrix/Overview/Overview';
import { scrollTableSx } from '../../Design/responsive';
import { QueryState } from '../../Design/QueryState';
import { CompletenessChip } from '../../Design/CompletenessChip';
import { formatRelative } from '../../Design/format';
import { WithGlossary } from '../../Glossary/GlossaryHint';
import { freshnessOf } from '../../Characters/Hub/freshness';
import { ClientBuildProbe } from './ClientBuildProbe';
import { AuctionatorConnectorCoverageForWorkspace } from './ConnectorScans/ConnectorScans';
import { CoverageCell, CoverageSectionId, captureDetail, captureStep, cellOf, coverageSections, isGap, summarize } from './coverage';
import { DataQualityForWorkspace } from '../DataQuality/Observing/Inbox';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { settingsText } from '../settingsText';
import { OwnAddonInstallCheck } from '../Addons/Report/OwnAddonInstallCheck';
import { ObserverErrorLedger, ObserverGapHint, useObserverErrors } from './ObserverErrors/ObserverErrorLedger';

const CoverageChip = ({ cell, clientBuild }: { cell: CoverageCell; clientBuild?: CharacterDetail['clientBuild'] }) => {
    const { coverage: text } = useTranslation(settingsText);
    const { locale } = useMessageFormat();
    const age = assessEvidenceAge(cell.observedAt, cell.id === 'mail' ? 'mailbox' : 'characterSection', useEvidenceAgeLimits());
    if (cell.freshness === undefined) return <Chip size='small' variant='outlined' label={text.notExposed} />;
    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 0.25, alignItems: 'flex-start' }}>
            <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap' }}>
                <CompletenessChip completeness={cell.completeness} />
                {cell.freshness === 'stale' && <WithGlossary term='stale'><Chip size='small' color='warning' label={text.staleChip} /></WithGlossary>}
            </Box>
            {cell.freshness !== 'none' && <Typography variant='caption' color='text.secondary'>{[formatRelative(cell.observedAt as Date | string, undefined, locale), ...evidenceAgeMarkers(age, locale)].join(' · ')}</Typography>}
            {cell.source && <Typography variant='caption' color='text.secondary'>{cell.source}</Typography>}
            {cell.id === 'clientBuild' && <ClientBuildProbe build={clientBuild} />}
        </Box>
    );
};

interface RowProps {
    character: CharacterDirectoryEntry;
    lockouts?: { completeness: number; observedAt?: Date; source?: string };
    professions?: { completeness?: number; observedAt?: Date | null };
    batchSources: Map<string, { source: string; importedAt: Date }>;
    onCells: (characterId: string, cells: CoverageCell[]) => void;
}

const foreverCells = (progress?: CharacterForeverProgression): CoverageCell[] => {
    const evidence = progress?.evidence;
    const origins = progress?.origins;
    const cell = (id: CoverageCell['id'], reading?: { observedAt?: Date | string | null } | null, source?: string) =>
        cellOf(id, reading && { completeness: SectionCompleteness.partial, observedAt: reading.observedAt, source });
    return [
        cell('legacyPoints', evidence?.legacyPoints, origins?.legacyPoints?.source?.toString()),
        cell('wellRested', evidence?.wellRested, origins?.wellRested?.source?.toString()),
        cell('legacyChallenges', evidence?.challenges, origins?.challenges?.source?.toString()),
        cell('libraryBooks', evidence?.libraryBooks, origins?.libraryBooks?.source?.toString()),
    ];
};

/** One matrix row. Section times come from existing queries; the per-character ones are read here. */
const CoverageRow = ({ character, lockouts, professions, batchSources, onCells }: RowProps) => {
    const id = character.id.toString();
    const [detail] = CharacterById.use({ id: character.id });
    const [quests] = QuestJournalForCharacter.use({ characterId: character.id });
    const [talents] = TalentsForCharacter.use({ characterId: character.id });
    const [reputation] = ReputationStateForCharacter.use({ characterId: character.id });
    const [forever] = ForeverProgressionForCharacter.use({ characterId: character.id });
    const mechanics = forever.data?.[0];
    const journal = quests.data?.[0];
    const c = detail.data;
    const clientBuild = c?.clientBuild;
    const latest = (c?.batches ?? []).map(batch => batchSources.get(batch.toString())).filter(Boolean)
        .sort((a, b) => new Date(b!.importedAt).getTime() - new Date(a!.importedAt).getTime())[0];
    // Provenance is the character's latest import batch, not a per-section record.
    const source = latest?.source;
    const ageLimits = useEvidenceAgeLimits();
    const cells = useMemo<CoverageCell[]>(() => ([
        cellOf('bags', c?.bags, source),
        cellOf('bank', c?.bank, source),
        cellOf('mail', c?.mail, source),
        cellOf('auctions', c?.auctions, source),
        { id: 'auctionMail' },
        cellOf('equipment', c?.equipment, source),
        cellOf('repairQuote', c?.repairQuote ? { ...c.repairQuote, completeness: SectionCompleteness.complete } : undefined, source),
        cellOf('professions', professions?.observedAt ? professions : c?.professions, source),
        cellOf('lockouts', lockouts, lockouts?.source ?? source),
        cellOf('quests', journal?.activeObservedAt ? { completeness: journal.completeness, observedAt: journal.activeObservedAt, source: journal.activeSource } : undefined),
        cellOf('questHistory', journal?.completedObservedAt ? { completeness: journal.completeness, observedAt: journal.completedObservedAt, source: journal.completedSource } : undefined),
        cellOf('talents', talents.data?.[0]),
        cellOf('reputation', reputation.data?.[0], source),
        cellOf('currency', c?.currency, source),
        cellOf('clientBuild', clientBuild, source),
        cellOf('mounts', c?.mounts, source),
        ...foreverCells(mechanics),
    ] as CoverageCell[]).map<CoverageCell>(cell => {
        if (!cell.freshness || cell.freshness === 'none') return cell;
        const age = assessEvidenceAge(cell.observedAt, cell.id === 'mail' ? 'mailbox' : 'characterSection', ageLimits);
        return { ...cell, freshness: age.stale ? 'stale' : 'fresh' };
    }), [c, clientBuild, journal, talents.data, reputation.data, lockouts, professions, source, mechanics, ageLimits]);
    const key = JSON.stringify(cells);
    useEffect(() => onCells(id, cells), [key]); // eslint-disable-line react-hooks/exhaustive-deps
    return (
        <TableRow>
            <TableCell component='th' scope='row'>
                <Button component={RouterLink} to={`/characters/${id}`} size='small'>{character.name.toString()}</Button>
            </TableCell>
            {cells.map(cell => <TableCell key={cell.id}><CoverageChip cell={cell} clientBuild={clientBuild} /></TableCell>)}
        </TableRow>
    );
};

const thirdParty = [
    { name: 'Alts Forever', note: 'altsForever' },
    { name: 'Syndicator', note: 'syndicator' },
    { name: 'Questie / RestedXP', note: 'questie' },
    { name: 'AutoBiographer', note: 'autoBiographer' },
    { name: 'LootAppraiser Reloaded', note: 'lootAppraiser' },
    { name: 'Gathering', note: 'gathering' },
    { name: 'Kiwi Farm', note: 'kiwiFarm' },
] as const;

const AuctionatorConnectorRow = ({ workspaceId }: { workspaceId: string }) => {
    const { coverage: { thirdParty: text } } = useTranslation(settingsText);
    const format = useMessageFormat();
    const [connector] = AuctionatorConnectorCoverageForWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    if (!connector.hasData) return null;
    const lastImportedAt = connector.data[0]?.lastImportedAt;
    return (
        <TableRow>
            <TableCell>{text.auctionatorConnector}</TableCell>
            <TableCell>
                {lastImportedAt
                    ? format.fill(text.lastAuctionatorConnectorImport, { when: format.dateTime(lastImportedAt) })
                    : text.noAuctionatorConnectorImport}
                <Typography variant='body2' color='text.secondary'>{text.auctionatorConnectorHint}</Typography>
            </TableCell>
        </TableRow>
    );
};

const ThirdPartySources = ({ workspaceId }: { workspaceId: string | undefined }) => {
    const { coverage: { thirdParty: text } } = useTranslation(settingsText);
    const format = useMessageFormat();
    const [health] = AllSourceHealth.use();
    const auctionator = (health.hasData ? health.data : []).filter(source => source.providerId.toLowerCase().includes('auctionator'));
    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Typography variant='h2' component='h2' sx={{ fontSize: 18 }}>{text.title}</Typography>
            <TableContainer component={Paper} variant='outlined'>
                <Table size='small' aria-label={text.tableAria} sx={scrollTableSx}>
                    <TableHead><TableRow><TableCell>{text.source}</TableCell><TableCell>{text.state}</TableCell></TableRow></TableHead>
                    <TableBody>
                        {auctionator.length === 0 && <TableRow><TableCell component='th' scope='row'>Auctionator</TableCell><TableCell>{text.noAuctionator}</TableCell></TableRow>}
                        {auctionator.map(source => {
                            const freshness = freshnessOf(source.lastDataAt);
                            return (
                                <TableRow key={source.id.toString()}>
                                    <TableCell component='th' scope='row'>Auctionator{source.isFixture ? text.fixture : ''}</TableCell>
                                    <TableCell>
                                        {freshness === 'none' ? text.noData : format.fill(freshness === 'stale' ? text.staleData : text.freshData, { when: formatRelative(source.lastDataAt, undefined, format.locale) })}
                                        {format.fill(text.scope, { scope: source.marketKey })}
                                    </TableCell>
                                </TableRow>
                            );
                        })}
                        {workspaceId && <AuctionatorConnectorRow key={workspaceId} workspaceId={workspaceId} />}
                        {thirdParty.map(source => <TableRow key={source.name}><TableCell component='th' scope='row'>{source.name}</TableCell><TableCell>{text.notes[source.note]}</TableCell></TableRow>)}
                    </TableBody>
                </Table>
            </TableContainer>
        </Box>
    );
};

/** Characters × sections: what the imports observed, how complete and how old, plus what to do in game for each gap. */
export const CoveragePage = () => {
    const { coverage: text } = useTranslation(settingsText);
    const format = useMessageFormat();
    const sectionLabel = (id: CoverageSectionId) => text.sections[id].label;
    const { selected } = useSelectedWorkspace();
    const workspaceId = selected?.id.toString();
    const observerErrors = useObserverErrors(selected?.id);
    const [characters] = CharactersInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: workspaceId as never } : undefined);
    const [history] = ImportHistory.when(!!workspaceId).use(workspaceId ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    const [lockouts] = ObservedLockoutsInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    const [matrix] = MatrixForWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    // Capture gap hints share the data-quality inbox query, so the addon version here is the same one MCP list_data_gaps reports (B-393).
    const [inbox] = DataQualityForWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    const inboxGaps = new Map((inbox.hasData ? inbox.data.coverage ?? [] : []).map(gap => [`${gap.characterId}:${gap.section}`, gap] as const));
    // undefined: the inbox does not list this section as a gap, so no version is claimed; null: listed, but the addon cannot say.
    const versionFor = (characterId: string, section: string): string | null | undefined =>
        inboxGaps.has(`${characterId}:${section}`) ? inboxGaps.get(`${characterId}:${section}`)?.addonVersion ?? null : undefined;
    const [cellsByCharacter, setCells] = useState<Record<string, CoverageCell[]>>({});

    const batchSources = useMemo(() => new Map((history.hasData ? history.data : []).map(batch =>
        [batch.id.toString(), { source: `${batch.sourceName} ${batch.sourceVersion}${batch.isDemo ? text.demoSuffix : ''}`, importedAt: batch.importedAt }] as const)), [history.data, history.hasData, text.demoSuffix]);
    const list = characters.hasData ? characters.data : [];
    const onCells = (characterId: string, cells: CoverageCell[]) => setCells(current => ({ ...current, [characterId]: cells }));
    const visible = Object.fromEntries(Object.entries(cellsByCharacter).filter(([id]) => list.some(character => character.id.toString() === id)));
    const summary = summarize(visible);

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 3 }}>
            <Box>
                <Typography variant='h1' component='h1'>{text.title}</Typography>
                <Typography color='text.secondary'>{text.intro}</Typography>
                <Typography color='text.secondary'>{text.clientBuildNote}</Typography>
            </Box>
            <OwnAddonInstallCheck workspace={selected?.id} />
            <QueryState isPerforming={characters.isPerforming} hasData={characters.hasData} isAuthorized={characters.isAuthorized} isSuccess={characters.isSuccess} isEmpty={list.length === 0} emptyMessage={text.empty}>
                <Typography role='status' variant='h6' component='p'>
                    {format.fill(list.length === 1 ? text.summaryOne : text.summaryOther, { fresh: summary.fresh, total: summary.total, count: list.length })}
                </Typography>
                <TableContainer component={Paper} variant='outlined'>
                    <Table size='small' aria-label={text.tableAria} sx={scrollTableSx}>
                        <TableHead>
                            <TableRow>
                                <TableCell>{text.character}</TableCell>
                                {coverageSections.map(section => <TableCell key={section.id}>{sectionLabel(section.id)}</TableCell>)}
                            </TableRow>
                        </TableHead>
                        <TableBody>
                            {list.map(character => {
                                const id = character.id.toString();
                                const lockout = (lockouts.hasData ? lockouts.data : []).find(entry => entry.id.toString() === id);
                                const professions = (matrix.hasData ? matrix.data.characters : []).find(entry => entry.characterId.toString() === id);
                                return (
                                    <CoverageRow
                                        key={id}
                                        character={character}
                                        lockouts={lockout ? { completeness: lockout.completeness, observedAt: lockout.observedAt, source: lockout.source?.toString() } : undefined}
                                        professions={professions ? { completeness: professions.importCompleteness, observedAt: professions.importObservedAt } : undefined}
                                        batchSources={batchSources}
                                        onCells={onCells} />
                                );
                            })}
                        </TableBody>
                    </Table>
                </TableContainer>
                <Typography variant='caption' color='text.secondary'>
                    {text.sourceNote}
                </Typography>
                <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
                    <Typography variant='h2' component='h2' sx={{ fontSize: 18 }}>{text.gapsTitle}</Typography>
                    {list.map(character => {
                        const cells = visible[character.id.toString()] ?? [];
                        const gaps = cells.filter(isGap);
                        const ledger = observerErrors.data?.find(row => row.id.toString() === character.id.toString());
                        const name = character.name.toString();
                        return (
                            <Box key={character.id.toString()}>
                                <Typography variant='subtitle2' component='h3'>{name}</Typography>
                                {gaps.length === 0
                                    ? <Typography variant='body2' color='text.secondary'>{text.noGaps}</Typography>
                                    : (
                                        <Box component='ul' aria-label={format.fill(text.gapsAria, { name })} sx={{ m: 0, pl: 2 }}>
                                            {gaps.map(cell => (
                                                <li key={cell.id}>
                                                    <strong>{sectionLabel(cell.id)}</strong>
                                                    {cell.freshness === 'none' ? text.unknown : cell.freshness === 'stale' ? text.stale : text.partial}: {format.fill(text.guidance, { action: format.fill(text.sections[cell.id].action, { name }) })}
                                                    <Typography variant='caption' color='text.secondary' component='span' sx={{ display: 'block' }}>
                                                        {format.fill(text.capture.afterStep, { step: format.fill(text.capture.steps[captureStep(cell.id)], { name }) })}
                                                        {' '}
                                                        {captureDetail(cell.observedAt, versionFor(character.id.toString(), cell.id), text.capture, format.fill, format.locale)}
                                                    </Typography>
                                                    <ObserverGapHint ledger={ledger} section={cell.id} observedAt={cell.observedAt} />
                                                </li>
                                            ))}
                                        </Box>
                                    )}
                            </Box>
                        );
                    })}
                </Box>
            </QueryState>
            {workspaceId && history.hasData && <CoverageImportDiff key={workspaceId} workspaceId={workspaceId} batches={history.data} />}
            {workspaceId && <ObserverErrorLedger result={observerErrors} characters={list} />}
            <ApiCapabilityProbe />
            <AddonCostReport characters={list} />
            <ThirdPartySources workspaceId={workspaceId} />
        </Box>
    );
};
