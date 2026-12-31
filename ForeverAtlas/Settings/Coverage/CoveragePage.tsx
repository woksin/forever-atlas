// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { assessEvidenceAge, evidenceAgeMarkers } from '../../Design/evidence';
import { useEvidenceAgeLimits } from '../../Design/EvidenceAgeContext';
import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { AtlasLinkButton } from '../../Design/AtlasLink';
import { Tag } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { AddonCostReport } from './AddonCostReport';
import { ApiCapabilityProbe } from './ApiCapabilityProbe';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CharactersInWorkspace, CharacterDirectoryEntry } from '../../Characters/Roster/Directory/Directory';
import { CharacterById, type CharacterDetail } from '../../Characters/Roster/Detail/Detail';
import { SectionCompleteness } from '../../Accounts/Import/SectionCompleteness';
import { CharacterForeverProgression, ForeverProgressionForCharacter } from '../../Progression/ForeverMechanics/Observing/Observing';
import { TalentsForCharacter } from '../../Characters/Talents/Observing/Observing';
import { ImportHistory } from '../../Accounts/Import/History/History';
import { CoverageImportDiff } from '../../Accounts/Import/Diff/ImportDiffPanel';
import { ObservedLockoutsInWorkspace } from '../../Agenda/Lockouts/Observing/Observing';
import { QuestJournalForCharacter } from '../../Progression/Quests/Journal/Journal';
import { ReputationStateForCharacter } from '../../Progression/Reputation/Progress/Progress';
import { AllSourceHealth } from '../../Market/Sources/Health/Health';
import { MatrixForWorkspace } from '../../Professions/Matrix/Overview/Overview';
import { NativeCardTable } from '../../Design/NativeCardTable';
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
import { AddonLoadoutSection } from '../Addons/Loadout/AddonLoadoutPanel';
import { MacroLibrarySection } from '../MacroLibrary/Viewing/MacroLibraryPanel';
import { SettingDriftSection } from '../SettingDrift/SettingDriftPanel';
import { ObserverErrorLedger, ObserverGapHint, useObserverErrors } from './ObserverErrors/ObserverErrorLedger';
import './Coverage.css';

const CoverageChip = ({ cell, clientBuild }: { cell: CoverageCell; clientBuild?: CharacterDetail['clientBuild'] }) => {
    const { coverage: text } = useTranslation(settingsText);
    const { locale } = useMessageFormat();
    const age = assessEvidenceAge(cell.observedAt, 'characterSection', useEvidenceAgeLimits());
    if (cell.freshness === undefined) return <Tag severity='secondary' value={text.notExposed} />;
    return (
        <div className='coverage-chip'>
            <div className='coverage-chip__tags'>
                <CompletenessChip completeness={cell.completeness} />
                {cell.freshness === 'stale' && <WithGlossary term='stale'><Tag severity='warn' value={text.staleChip} /></WithGlossary>}
            </div>
            {cell.freshness !== 'none' && <small className='coverage-chip__detail'>{[formatRelative(cell.observedAt as Date | string, undefined, locale), ...evidenceAgeMarkers(age, locale)].join(' · ')}</small>}
            {cell.source && <small className='coverage-chip__detail'>{cell.source}</small>}
            {cell.id === 'clientBuild' && <ClientBuildProbe build={clientBuild} />}
        </div>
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
    const [detail] = CharacterById.use({ workspaceId: character.workspaceId, id: character.id });
    const [quests] = QuestJournalForCharacter.use({ characterId: character.id });
    const [talents] = TalentsForCharacter.use({ characterId: character.id });
    const [reputation] = ReputationStateForCharacter.use({ characterId: character.id });
    const [forever] = ForeverProgressionForCharacter.use({ characterId: character.id });
    const mechanics = forever.data?.[0];
    const journal = quests.data?.[0];
    const c = detail.isReady && detail.hasData ? detail.data : undefined;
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
        const age = assessEvidenceAge(cell.observedAt, 'characterSection', ageLimits);
        return { ...cell, freshness: age.stale ? 'stale' : 'fresh' };
    }), [c, clientBuild, journal, talents.data, reputation.data, lockouts, professions, source, mechanics, ageLimits]);
    const key = JSON.stringify(cells);
    useEffect(() => onCells(id, cells), [key]);
    return (
        <tr>
            <th scope='row'>
                <AtlasLinkButton variant='ghost' to={`/characters/${id}`} size='small'>{character.name.toString()}</AtlasLinkButton>
            </th>
            {cells.map(cell => <td key={cell.id}><CoverageChip cell={cell} clientBuild={clientBuild} /></td>)}
        </tr>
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
        <tr>
            <td>{text.auctionatorConnector}</td>
            <td>
                {lastImportedAt
                    ? format.fill(text.lastAuctionatorConnectorImport, { when: format.dateTime(lastImportedAt) })
                    : text.noAuctionatorConnectorImport}
                <p className='coverage-section__note coverage-section__note--small'>{text.auctionatorConnectorHint}</p>
            </td>
        </tr>
    );
};

const ThirdPartySources = ({ workspaceId }: { workspaceId: string | undefined }) => {
    const { coverage: { thirdParty: text } } = useTranslation(settingsText);
    const format = useMessageFormat();
    const [health] = AllSourceHealth.use();
    const auctionator = (health.isReady && health.hasData ? health.data : []).filter(source => source.providerId.toLowerCase().includes('auctionator'));
    return (
        <section className='coverage-section'>
            <h2 className='coverage-section__heading coverage-section__heading--large'>{text.title}</h2>
            <NativeCardTable aria-label={text.tableAria} layout='scroll'>
                    <thead><tr><th scope='col'>{text.source}</th><th scope='col'>{text.state}</th></tr></thead>
                    <tbody>
                        {auctionator.length === 0 && <tr><th scope='row'>Auctionator</th><td>{text.noAuctionator}</td></tr>}
                        {auctionator.map(source => {
                            const freshness = freshnessOf(source.lastDataAt);
                            return (
                                <tr key={source.id.toString()}>
                                    <th scope='row'>Auctionator{source.isFixture ? text.fixture : ''}</th>
                                    <td>
                                        {freshness === 'none' ? text.noData : format.fill(freshness === 'stale' ? text.staleData : text.freshData, { when: formatRelative(source.lastDataAt, undefined, format.locale) })}
                                        {format.fill(text.scope, { scope: source.marketKey })}
                                    </td>
                                </tr>
                            );
                        })}
                        {workspaceId && <AuctionatorConnectorRow key={workspaceId} workspaceId={workspaceId} />}
                        {thirdParty.map(source => <tr key={source.name}><th scope='row'>{source.name}</th><td>{text.notes[source.note]}</td></tr>)}
                    </tbody>
            </NativeCardTable>
        </section>
    );
};

/** Characters × sections: what the imports observed, how complete and how old, plus what to do in game for each gap. */
export const CoveragePage = () => {
    const { coverage: text } = useTranslation(settingsText);
    const format = useMessageFormat();
    const sectionLabel = (id: CoverageSectionId) => text.sections[id].label;
    const { selected } = useSelectedWorkspace();
    const selectedId = selected?.id;
    const workspaceId = selectedId?.toString();
    const observerErrors = useObserverErrors(selectedId);
    const [characters] = CharactersInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: workspaceId as never } : undefined);
    const [history] = ImportHistory.when(!!workspaceId).use(workspaceId ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    const [lockouts] = ObservedLockoutsInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    const [matrix] = MatrixForWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    // Capture gap hints share the data-quality inbox query, so the addon version here is the same one MCP list_data_gaps reports (B-393).
    const [inbox] = DataQualityForWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    const inboxGaps = new Map((inbox.isReady && inbox.hasData ? inbox.data.coverage ?? [] : []).map(gap => [`${gap.characterId}:${gap.section}`, gap] as const));
    // undefined: the inbox does not list this section as a gap, so no version is claimed; null: listed, but the addon cannot say.
    const versionFor = (characterId: string, section: string): string | null | undefined =>
        inboxGaps.has(`${characterId}:${section}`) ? inboxGaps.get(`${characterId}:${section}`)?.addonVersion ?? null : undefined;
    const [cellsByCharacter, setCells] = useState<Record<string, CoverageCell[]>>({});

    const batchSources = useMemo(() => new Map((history.isReady && history.hasData ? history.data : []).map(batch =>
        [batch.id.toString(), { source: `${batch.sourceName} ${batch.sourceVersion}${batch.isDemo ? text.demoSuffix : ''}`, importedAt: batch.importedAt }] as const)), [history.data, history.hasData, text.demoSuffix]);
    const list = characters.isReady && characters.hasData ? characters.data : [];
    const onCells = (characterId: string, cells: CoverageCell[]) => setCells(current => ({ ...current, [characterId]: cells }));
    const visible = Object.fromEntries(Object.entries(cellsByCharacter).filter(([id]) => list.some(character => character.id.toString() === id)));
    const summary = summarize(visible);

    return (
        <div className='coverage-page'>
            <div>
                <h1 className='coverage-page__title'>{text.title}</h1>
                <p className='coverage-section__note'>{text.intro}</p>
                <p className='coverage-section__note'>{text.clientBuildNote}</p>
            </div>
            <OwnAddonInstallCheck workspace={selected?.id} />
            <QueryState isReady={characters.isReady} isPerforming={characters.isPerforming} hasData={characters.hasData} isAuthorized={characters.isAuthorized} isSuccess={characters.isSuccess} isEmpty={list.length === 0} emptyMessage={text.empty}>
                <p className='coverage-section__heading' role='status'>
                    {format.fill(list.length === 1 ? text.summaryOne : text.summaryOther, { fresh: summary.fresh, total: summary.total, count: list.length })}
                </p>
                <NativeCardTable aria-label={text.tableAria} layout='scroll'>
                        <thead>
                            <tr>
                                <th scope='col'>{text.character}</th>
                                {coverageSections.map(section => <th scope='col' key={section.id}>{sectionLabel(section.id)}</th>)}
                            </tr>
                        </thead>
                        <tbody>
                            {list.map(character => {
                                const id = character.id.toString();
                                const lockout = (lockouts.isReady && lockouts.hasData ? lockouts.data : []).find(entry => entry.id.toString() === id);
                                const professions = (matrix.isReady && matrix.hasData ? matrix.data.characters : []).find(entry => entry.characterId.toString() === id);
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
                        </tbody>
                </NativeCardTable>
                <small className='coverage-section__note'>
                    {text.sourceNote}
                </small>
                <section className='coverage-section'>
                    <h2 className='coverage-section__heading coverage-section__heading--large'>{text.gapsTitle}</h2>
                    {list.map(character => {
                        const cells = visible[character.id.toString()] ?? [];
                        const gaps = cells.filter(isGap);
                        const ledger = observerErrors.data?.find(row => row.id.toString() === character.id.toString());
                        const name = character.name.toString();
                        if (gaps.length === 0) return (
                            <div key={character.id.toString()}>
                                <h3 className='coverage-section__subheading'>{name}</h3>
                                <p className='coverage-section__note coverage-section__note--small'>{text.noGaps}</p>
                            </div>
                        );
                        return (
                            <details key={character.id.toString()}>
                                <summary><h3 className='coverage-section__subheading'>{format.fill(gaps.length === 1 ? text.gapCountOne : text.gapCountOther, { name, count: format.number(gaps.length) })}</h3></summary>
                                <ul className='coverage-list' aria-label={format.fill(text.gapsAria, { name })}>
                                    {gaps.map(cell => (
                                        <li key={cell.id}>
                                            <strong>{sectionLabel(cell.id)}</strong>
                                            {cell.freshness === 'none' ? text.unknown : cell.freshness === 'stale' ? text.stale : text.partial}: {format.fill(text.guidance, { action: format.fill(text.sections[cell.id].action, { name }) })}
                                            <small className='coverage-hint coverage-hint--secondary'>
                                                {format.fill(text.capture.afterStep, { step: format.fill(text.capture.steps[captureStep(cell.id)], { name }) })}
                                                {' '}
                                                {captureDetail(cell.observedAt, versionFor(character.id.toString(), cell.id), text.capture, format.fill, format.locale)}
                                            </small>
                                            <ObserverGapHint ledger={ledger} section={cell.id} observedAt={cell.observedAt} />
                                        </li>
                                    ))}
                                </ul>
                            </details>
                        );
                    })}
                </section>
            </QueryState>
            {workspaceId && history.hasData && <CoverageImportDiff key={workspaceId} workspaceId={workspaceId} batches={history.data} />}
            {workspaceId && <ObserverErrorLedger result={observerErrors} characters={list} />}
            <ApiCapabilityProbe />
            <AddonCostReport characters={list} />
            <AddonLoadoutSection workspaceId={selectedId} roster={list} />
            <SettingDriftSection workspaceId={selectedId} roster={list} />
            <MacroLibrarySection workspaceId={selectedId} roster={list} />
            <ThirdPartySources workspaceId={workspaceId} />
        </div>
    );
};
