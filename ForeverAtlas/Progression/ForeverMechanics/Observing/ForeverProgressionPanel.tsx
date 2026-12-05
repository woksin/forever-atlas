// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ReactNode } from 'react';
import { Box, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import type { Guid } from '@cratis/fundamentals';
import { Link as RouterLink } from 'react-router-dom';
import { freshnessOf } from '../../../Characters/Hub/freshness';
import { QueryState } from '../../../Design/QueryState';
import { formatRelative } from '../../../Design/format';
import { CharacterForeverProgression, ForeverProgressionForCharacter } from './Observing';

type Evidence = CharacterForeverProgression['evidence'];
type Origins = CharacterForeverProgression['origins'];

interface ReadingProps {
    title: string;
    origin?: Origins[keyof Origins] | null;
    reading?: { observedAt?: Date | string | null } | null;
    children?: ReactNode;
}

const Reading = ({ title, origin, reading, children }: ReadingProps) => {
    const observedAt = reading?.observedAt;
    return (
        <Box sx={{ minWidth: 0 }}>
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' }}>
                <Typography component='h3' variant='subtitle1'>{title}</Typography>
                {freshnessOf(observedAt) === 'stale' && <Chip size='small' color='warning' label='Stale' />}
            </Box>
            {reading ? <>
                {children}
                <Typography color='text.secondary' variant='caption'>{origin?.source?.toString() ?? 'Unknown source'} · {observedAt ? formatRelative(observedAt) : 'Capture time unknown'} · Partial evidence</Typography>
            </> : <Typography color='text.secondary' variant='body2'>Not observed</Typography>}
        </Box>
    );
};

const ChallengeTable = ({ rows }: { rows: NonNullable<Evidence['challenges']>['rows'] }) => (
    <TableContainer sx={{ maxHeight: 320 }} tabIndex={0} aria-label='Legacy challenge observations'>
        <Table stickyHeader size='small' aria-label='Legacy challenges'>
            <TableHead><TableRow><TableCell>Challenge</TableCell><TableCell>Character completion</TableCell><TableCell align='right'>Reward points</TableCell></TableRow></TableHead>
            <TableBody>{rows.map(row => <TableRow key={row.achievementId}>
                <TableCell component='th' scope='row'>{row.title ?? `Achievement #${row.achievementId}`}</TableCell>
                <TableCell>{row.completed == null ? 'Unknown' : row.completed ? 'Complete' : 'Not complete'}</TableCell>
                <TableCell align='right'>{row.rewardPoints}</TableCell>
            </TableRow>)}</TableBody>
        </Table>
    </TableContainer>
);

const Challenges = ({ challenges, detailed }: { challenges: Evidence['challenges']; detailed: boolean }) => challenges && <>
    <Typography variant='body2'>{challenges.rows.length} challenge records · {challenges.rows.filter(row => row.completed).length} reported complete</Typography>
    {detailed && <ChallengeTable rows={challenges.rows} />}
</>;

const LibraryBooks = ({ books, detailed }: { books: Evidence['libraryBooks']; detailed: boolean }) => books && <>
    <Typography variant='body2'>{books.rows.length} completed book quests observed. Unlisted books are unknown.</Typography>
    {detailed && <Typography variant='body2'>Quest IDs: {books.rows.map(row => row.questId).join(', ')}</Typography>}
</>;

const Readings = ({ evidence, origins, detailed, characterId }: { evidence: Evidence; origins: Origins; detailed: boolean; characterId: Guid }) => (
    <Box sx={{ display: 'grid', gap: 2, mt: 1, gridTemplateColumns: detailed ? '1fr' : { xs: '1fr', sm: 'repeat(2, minmax(0, 1fr))' } }}>
        <Reading title='Legacy points' origin={origins.legacyPoints} reading={evidence.legacyPoints}>
            <Typography variant='body2'>Account spendable pool: {evidence.legacyPoints?.pool ?? 'Unknown'} · Spent on this character: {evidence.legacyPoints?.spent ?? 'Unknown'}</Typography>
        </Reading>
        <Reading title='Well Rested' origin={origins.wellRested} reading={evidence.wellRested}>
            <Typography variant='body2'>Rank {evidence.wellRested?.rank}</Typography>
        </Reading>
        <Reading title='Legacy challenges' origin={origins.challenges} reading={evidence.challenges}>
            <Challenges challenges={evidence.challenges} detailed={detailed} />
        </Reading>
        <Reading title='Library books' origin={origins.libraryBooks} reading={evidence.libraryBooks}>
            <LibraryBooks books={evidence.libraryBooks} detailed={detailed} />
        </Reading>
        {!detailed && <Typography component={RouterLink} to={`/progression?tab=forever&character=${characterId}`} variant='body2'>View evidence in Progression</Typography>}
    </Box>
);

export const ForeverProgressionPanel = ({ characterId, detailed = false }: { characterId: Guid; detailed?: boolean }) => {
    const [result] = ForeverProgressionForCharacter.use({ characterId });
    const progress = result.data?.[0];
    return (
        <Paper variant='outlined' sx={{ p: 2 }}>
            <Typography component='h2' variant='h6'>Forever progression</Typography>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={!progress} emptyMessage='No Forever progression has been observed for this character.'>
                {progress && <Readings evidence={progress.evidence} origins={progress.origins} detailed={detailed} characterId={characterId} />}
            </QueryState>
        </Paper>
    );
};
