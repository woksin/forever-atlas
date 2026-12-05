// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useMemo, useState } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import { Box, Button, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CharactersInWorkspace, CharacterDirectoryEntry } from '../../Characters/Roster/Directory/Directory';
import { CharacterById, type CharacterDetail } from '../../Characters/Roster/Detail/Detail';
import { SectionCompleteness } from '../../Accounts/Import/SectionCompleteness';
import { CharacterForeverProgression, ForeverProgressionForCharacter } from '../../Progression/ForeverMechanics/Observing/Observing';
import { TalentsForCharacter } from '../../Characters/Talents/Observing/TalentsQuery';
import { ImportHistory } from '../../Accounts/Import/History/History';
import { ObservedLockoutsInWorkspace } from '../../Agenda/Lockouts/Observing/Observing';
import { QuestJournalForCharacter } from '../../Progression/Quests/Journal/Journal';
import { ReputationStateForCharacter } from '../../Progression/Reputation/Progress/Progress';
import { AllSourceHealth } from '../../Market/Sources/Health/Health';
import { MatrixForWorkspace } from '../../Professions/Matrix/Overview/Overview';
import { QueryState } from '../../Design/QueryState';
import { CompletenessChip } from '../../Design/CompletenessChip';
import { formatRelative } from '../../Design/format';
import { freshnessOf } from '../../Characters/Hub/freshness';
import { ClientBuildProbe } from './ClientBuildProbe';
import { CoverageCell, cellOf, coverageSections, guidanceFor, isGap, summarize } from './coverage';

const CoverageChip = ({ cell, clientBuild }: { cell: CoverageCell; clientBuild?: CharacterDetail['clientBuild'] }) => {
    if (cell.freshness === undefined) return <Chip size='small' variant='outlined' label='Not exposed' />;
    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 0.25, alignItems: 'flex-start' }}>
            <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap' }}>
                <CompletenessChip completeness={cell.completeness} />
                {cell.freshness === 'stale' && <Chip size='small' color='warning' label='Stale' />}
            </Box>
            {cell.freshness !== 'none' && <Typography variant='caption' color='text.secondary'>{formatRelative(cell.observedAt as Date | string)}</Typography>}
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
    const cells = useMemo<CoverageCell[]>(() => [
        cellOf('bags', c?.bags, source),
        cellOf('bank', c?.bank, source),
        cellOf('mail', c?.mail, source),
        cellOf('auctions', c?.auctions, source),
        { id: 'auctionMail' },
        cellOf('equipment', c?.equipment, source),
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
    ], [c, clientBuild, journal, talents.data, reputation.data, lockouts, professions, source, mechanics]);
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
    { name: 'Alts Forever', note: 'Original-account Legacy points and Well Rested rank can be imported. Capture times are unknown; Alts Forever does not provide library books or challenge observations.' },
    { name: 'Syndicator', note: 'Not exposed: Atlas has no Syndicator adapter, so no observation time or completeness is recorded.' },
    { name: 'Questie / RestedXP', note: 'Partial quest completion evidence. These files have no quest observation time and do not count as client quest coverage.' },
    { name: 'AutoBiographer', note: 'Not exposed: journey moments are imported from the file you provide; no section observation time or completeness is recorded.' },
    { name: 'LootAppraiser Reloaded', note: 'Saved sessions can be imported in Farming. No per-character coverage or completeness is recorded.' },
    { name: 'Gathering', note: 'No session adapter: SavedVariables contain cumulative stats, not individual sessions.' },
    { name: 'Kiwi Farm', note: 'No session adapter: finishing a session merges it into aggregate statistics.' },
];

const ThirdPartySources = () => {
    const [health] = AllSourceHealth.use();
    const auctionator = (health.hasData ? health.data : []).filter(source => source.providerId.toLowerCase().includes('auctionator'));
    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Typography variant='h2' component='h2' sx={{ fontSize: 18 }}>Third-party sources</Typography>
            <TableContainer component={Paper} variant='outlined'>
                <Table size='small' aria-label='Third-party sources'>
                    <TableHead><TableRow><TableCell>Source</TableCell><TableCell>State</TableCell></TableRow></TableHead>
                    <TableBody>
                        {auctionator.length === 0 && <TableRow><TableCell>Auctionator</TableCell><TableCell>No Auctionator scan has been ingested. Prices are market data for a scope, not per-character.</TableCell></TableRow>}
                        {auctionator.map(source => {
                            const freshness = freshnessOf(source.lastDataAt);
                            return (
                                <TableRow key={source.id.toString()}>
                                    <TableCell>Auctionator{source.isFixture ? ' (fixture)' : ''}</TableCell>
                                    <TableCell>
                                        {freshness === 'none' ? 'No data received' : <>{freshness === 'stale' ? 'Stale' : 'Fresh'} · data {formatRelative(source.lastDataAt)}</>}
                                        {' '}· market scope {source.marketKey}; completeness is not recorded.
                                    </TableCell>
                                </TableRow>
                            );
                        })}
                        {thirdParty.map(source => <TableRow key={source.name}><TableCell>{source.name}</TableCell><TableCell>{source.note}</TableCell></TableRow>)}
                    </TableBody>
                </Table>
            </TableContainer>
        </Box>
    );
};

/** Characters × sections: what the imports observed, how complete and how old, plus what to do in game for each gap. */
export const CoveragePage = () => {
    const { selected } = useSelectedWorkspace();
    const workspaceId = selected?.id.toString();
    const [characters] = CharactersInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: workspaceId as never } : undefined);
    const [history] = ImportHistory.when(!!workspaceId).use(workspaceId ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    const [lockouts] = ObservedLockoutsInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    const [matrix] = MatrixForWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    const [cellsByCharacter, setCells] = useState<Record<string, CoverageCell[]>>({});

    const batchSources = useMemo(() => new Map((history.hasData ? history.data : []).map(batch =>
        [batch.id.toString(), { source: `${batch.sourceName} ${batch.sourceVersion}${batch.isDemo ? ' (demo)' : ''}`, importedAt: batch.importedAt }] as const)), [history.data, history.hasData]);
    const list = characters.hasData ? characters.data : [];
    const onCells = (characterId: string, cells: CoverageCell[]) => setCells(current => ({ ...current, [characterId]: cells }));
    const visible = Object.fromEntries(Object.entries(cellsByCharacter).filter(([id]) => list.some(character => character.id.toString() === id)));
    const summary = summarize(visible);

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 3 }}>
            <Box>
                <Typography variant='h1' component='h1'>Data coverage</Typography>
                <Typography color='text.secondary'>Which sections each character's imports observed, how complete they are and how old. Stale means observed more than seven days ago. A previously observed section is a snapshot, not a live reading.</Typography>
                <Typography color='text.secondary'>Client build shows only facts reported by the client. Atlas does not use these readings to assign a ruleset or flavor.</Typography>
            </Box>
            <QueryState isPerforming={characters.isPerforming} hasData={characters.hasData} isAuthorized={characters.isAuthorized} isSuccess={characters.isSuccess} isEmpty={list.length === 0} emptyMessage='No characters yet. Load the demo workspace or import SavedVariables from Settings.'>
                <Typography role='status' variant='h6' component='p'>
                    {summary.fresh} of {summary.total} sections fresh on {list.length} {list.length === 1 ? 'character' : 'characters'}
                </Typography>
                <TableContainer component={Paper} variant='outlined'>
                    <Table size='small' aria-label='Data coverage'>
                        <TableHead>
                            <TableRow>
                                <TableCell>Character</TableCell>
                                {coverageSections.map(section => <TableCell key={section.id}>{section.label}</TableCell>)}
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
                    Source is the character's latest import batch, not a per-section record. Auction mail is a log of invoices seen in the mailbox; Atlas keeps each invoice but not the section's completeness or observation time, so it is not exposed here.
                </Typography>
                <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
                    <Typography variant='h2' component='h2' sx={{ fontSize: 18 }}>Gaps and what to do</Typography>
                    {list.map(character => {
                        const cells = visible[character.id.toString()] ?? [];
                        const gaps = cells.filter(isGap);
                        const name = character.name.toString();
                        return (
                            <Box key={character.id.toString()}>
                                <Typography variant='subtitle2' component='h3'>{name}</Typography>
                                {gaps.length === 0
                                    ? <Typography variant='body2' color='text.secondary'>No gaps in the exposed sections.</Typography>
                                    : (
                                        <Box component='ul' aria-label={`Gaps for ${name}`} sx={{ m: 0, pl: 2 }}>
                                            {gaps.map(cell => (
                                                <li key={cell.id}>
                                                    <strong>{coverageSections.find(section => section.id === cell.id)!.label}</strong>
                                                    {cell.freshness === 'none' ? ' (unknown)' : cell.freshness === 'stale' ? ' (stale)' : ' (partial)'}: {guidanceFor(cell.id, name)}
                                                </li>
                                            ))}
                                        </Box>
                                    )}
                            </Box>
                        );
                    })}
                </Box>
            </QueryState>
            <ThirdPartySources />
        </Box>
    );
};
