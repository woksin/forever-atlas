// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ReactNode } from 'react';
import { Box, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Link as RouterLink } from 'react-router-dom';
import { freshnessOf } from '../../../Characters/Hub/freshness';
import { QueryState } from '../../../Design/QueryState';
import { formatRelative } from '../../../Design/format';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { foreverText } from '../foreverText';
import { CharacterForeverProgression, ForeverProgressionForCharacter } from './Observing';
import { panelPadding, scrollTableSx } from '../../../Design/responsive';

type Evidence = CharacterForeverProgression['evidence'];
type Origins = CharacterForeverProgression['origins'];

interface ReadingProps {
    title: string;
    origin?: Origins[keyof Origins] | null;
    reading?: { observedAt?: Date | string | null } | null;
    children?: ReactNode;
}

const Reading = ({ title, origin, reading, children }: ReadingProps) => {
    const { reading: text } = useTranslation(foreverText);
    const observedAt = reading?.observedAt;
    return (
        <Box sx={{ minWidth: 0 }}>
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' }}>
                <Typography component='h3' variant='subtitle1'>{title}</Typography>
                {freshnessOf(observedAt) === 'stale' && <Chip size='small' color='warning' label={text.stale} />}
            </Box>
            {reading ? <>
                {children}
                <Typography color='text.secondary' variant='caption'>{fillTemplate(text.line, { source: origin?.source?.toString() ?? text.unknownSource, when: observedAt ? formatRelative(observedAt) : text.captureUnknown, partial: text.partial })}</Typography>
            </> : <Typography color='text.secondary' variant='body2'>{text.notObserved}</Typography>}
        </Box>
    );
};

const ChallengeTable = ({ rows }: { rows: NonNullable<Evidence['challenges']>['rows'] }) => {
    const { challenges: text } = useTranslation(foreverText);
    return (
    <TableContainer sx={{ maxHeight: 320 }} tabIndex={0} aria-label={text.tableLabel}>
        <Table stickyHeader size='small' aria-label={text.table} sx={scrollTableSx}>
            <TableHead><TableRow><TableCell>{text.challenge}</TableCell><TableCell>{text.completion}</TableCell><TableCell align='right'>{text.rewardPoints}</TableCell></TableRow></TableHead>
            <TableBody>{rows.map(row => <TableRow key={row.achievementId}>
                <TableCell component='th' scope='row'>{row.title ?? fillTemplate(text.achievement, { id: row.achievementId })}</TableCell>
                <TableCell>{row.completed == null ? text.unknown : row.completed ? text.complete : text.notComplete}</TableCell>
                <TableCell align='right'>{row.rewardPoints}</TableCell>
            </TableRow>)}</TableBody>
        </Table>
    </TableContainer>
    );
};

const Challenges = ({ challenges, detailed }: { challenges: Evidence['challenges']; detailed: boolean }) => {
    const { challenges: text } = useTranslation(foreverText);
    return challenges && <>
        <Typography variant='body2'>{fillTemplate(text.summary, { records: challenges.rows.length, complete: challenges.rows.filter(row => row.completed).length })}</Typography>
        {detailed && <ChallengeTable rows={challenges.rows} />}
    </>;
};

const LibraryBooks = ({ books, detailed }: { books: Evidence['libraryBooks']; detailed: boolean }) => {
    const { books: text } = useTranslation(foreverText);
    return books && <>
        <Typography variant='body2'>{fillTemplate(text.summary, { count: books.rows.length })}</Typography>
        {detailed && <Typography variant='body2'>{fillTemplate(text.questIds, { ids: books.rows.map(row => row.questId).join(', ') })}</Typography>}
    </>;
};

const Readings = ({ evidence, origins, detailed, characterId }: { evidence: Evidence; origins: Origins; detailed: boolean; characterId: Guid }) => {
    const { readings: text } = useTranslation(foreverText);
    return (
    <Box sx={{ display: 'grid', gap: 2, mt: 1, gridTemplateColumns: detailed ? '1fr' : { xs: '1fr', sm: 'repeat(2, minmax(0, 1fr))' } }}>
        <Reading title={text.legacyPoints} origin={origins.legacyPoints} reading={evidence.legacyPoints}>
            <Typography variant='body2'>{fillTemplate(text.pool, { pool: evidence.legacyPoints?.pool ?? text.unknown, spent: evidence.legacyPoints?.spent ?? text.unknown })}</Typography>
        </Reading>
        <Reading title={text.wellRested} origin={origins.wellRested} reading={evidence.wellRested}>
            <Typography variant='body2'>{fillTemplate(text.rank, { rank: evidence.wellRested?.rank ?? '' })}</Typography>
        </Reading>
        <Reading title={text.legacyChallenges} origin={origins.challenges} reading={evidence.challenges}>
            <Challenges challenges={evidence.challenges} detailed={detailed} />
        </Reading>
        <Reading title={text.libraryBooks} origin={origins.libraryBooks} reading={evidence.libraryBooks}>
            <LibraryBooks books={evidence.libraryBooks} detailed={detailed} />
        </Reading>
        {!detailed && <Typography component={RouterLink} to={`/progression?tab=forever&character=${characterId}`} variant='body2'>{text.viewEvidence}</Typography>}
    </Box>
    );
};

export const ForeverProgressionPanel = ({ characterId, detailed = false }: { characterId: Guid; detailed?: boolean }) => {
    const { panel: text } = useTranslation(foreverText);
    const [result] = ForeverProgressionForCharacter.use({ characterId });
    const progress = result.data?.[0];
    return (
        <Paper variant='outlined' sx={{ p: panelPadding }}>
            <Typography component='h2' variant='h6'>{text.title}</Typography>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={!progress} emptyMessage={text.empty}>
                {progress && <Readings evidence={progress.evidence} origins={progress.origins} detailed={detailed} characterId={characterId} />}
            </QueryState>
        </Paper>
    );
};
