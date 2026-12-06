// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Box, Checkbox, Chip, MenuItem, Paper, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography, useMediaQuery } from '@mui/material';
import { useTheme } from '@mui/material/styles';
import { type CharacterDirectoryEntry, CharactersInWorkspace } from './Directory';
import type { CharacterRole } from '../Roles/CharacterRole';
import { Guid } from '@cratis/fundamentals';
import { BulkSelection, useBulkSelection } from '../../../Design/BulkEdit/bulkEdit';
import { CharacterRolesBulkEdit } from '../Roles/CharacterRolesBulkEdit';
import { CharacterRolesEditor } from '../Roles/CharacterRolesEditor';
import { characterRolesText } from '../Roles/characterRolesText';
import { roleOptions } from '../Roles/roleOptions';
import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';
import { QueryState } from '../../../Design/QueryState';
import { formatRelative, isStale } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { charactersText } from '../../charactersText';

export interface CharacterDirectoryPageProps {
    workspaceId?: string;
}

const DirectoryRows = ({ rows, selection }: { rows: readonly CharacterDirectoryEntry[]; selection: BulkSelection }) => {
    const { directory: text } = useTranslation(charactersText);
    const roleText = useTranslation(characterRolesText);
    const format = useMessageFormat();
    const navigate = useNavigate();
    const theme = useTheme();
    const stacked = useMediaQuery(theme.breakpoints.down('sm'));
    const labels = (roles: readonly CharacterRole[] | null | undefined) => roleOptions.flatMap(({ value, label }) =>
        roles?.includes(value) ? [roleText[label]] : []).join(' · ');

    const checkbox = (row: CharacterDirectoryEntry) => !row.retiredAt && <Checkbox size='small' checked={selection.has(row.id.toString())}
        onClick={event => event.stopPropagation()} onChange={() => selection.toggle(row.id.toString())}
        slotProps={{ input: { 'aria-label': format.fill(roleText.bulkSelect, { name: row.name.toString() }) } }} />;

    return stacked ? (
        <Stack component='ul' aria-label={text.ariaLabel} spacing={1} sx={{ listStyle: 'none', m: 0, p: 0 }}>
            {rows.map(c => (
                <Paper key={c.id.toString()} component='li' variant='outlined' tabIndex={0} sx={{ p: 1.5, cursor: 'pointer', display: 'flex', flexDirection: 'column', gap: 0.5 }} onClick={() => navigate(`/characters/${c.id}`)} onKeyDown={e => { if ((e.key === 'Enter' || e.key === ' ') && e.target === e.currentTarget) { e.preventDefault(); navigate(`/characters/${c.id}`); } }}>
                    <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 1 }}>
                        {checkbox(c)}
                        <Typography sx={{ fontWeight: 700, overflowWrap: 'anywhere' }}>{c.name}</Typography>
                        {isStale(c.lastObservedAt) && <Chip size='small' color='warning' label={text.stale} />}
                    </Box>
                    <Typography variant='body2' color='text.secondary'>{c.level ?? text.unknown} · {c.class ?? text.unknown} · {c.faction ?? text.unknown}</Typography>
                    <Typography variant='caption' color='text.secondary'>{c.region} · {c.ruleset} · {formatRelative(c.lastObservedAt, undefined, format.locale)}</Typography>
                    {!!c.roles?.length && <Typography variant='caption' color='text.secondary'>{labels(c.roles)}</Typography>}
                    <Box>{c.bankCompleteness === SectionCompleteness.unknown ? <Chip size='small' variant='outlined' label={`${text.bank}: ${text.unknown}`} /> : <Chip size='small' color='success' label={`${text.bank}: ${text.known}`} />}</Box>
                </Paper>
            ))}
        </Stack>
    ) : (
        <TableContainer component={Paper} variant='outlined'>
            <Table size='small' aria-label={text.ariaLabel}>
                <TableHead>
                    <TableRow>
                        <TableCell padding='checkbox' />
                        {[text.name, roleText.title, text.class, text.level, text.faction, text.regionRuleset, text.lastObserved, text.bank, text.stale].map(h => <TableCell key={h}>{h}</TableCell>)}
                    </TableRow>
                </TableHead>
                <TableBody>
                    {rows.map(c => (
                        <TableRow key={c.id.toString()} hover tabIndex={0} sx={{ cursor: 'pointer' }} onClick={() => navigate(`/characters/${c.id}`)} onKeyDown={e => { if ((e.key === 'Enter' || e.key === ' ') && e.target === e.currentTarget) { e.preventDefault(); navigate(`/characters/${c.id}`); } }}>
                            <TableCell padding='checkbox'>{checkbox(c)}</TableCell>
                            <TableCell>{c.name}</TableCell>
                            <TableCell>{labels(c.roles) || '—'}</TableCell>
                            <TableCell>{c.class ?? text.unknown}</TableCell>
                            <TableCell>{c.level ?? text.unknown}</TableCell>
                            <TableCell>{c.faction ?? text.unknown}</TableCell>
                            <TableCell>{c.region} · {c.ruleset}</TableCell>
                            <TableCell>{formatRelative(c.lastObservedAt, undefined, format.locale)}</TableCell>
                            <TableCell>{c.bankCompleteness === SectionCompleteness.unknown ? <Chip size='small' variant='outlined' label={text.unknown} /> : <Chip size='small' color='success' label={text.known} />}</TableCell>
                            <TableCell>{isStale(c.lastObservedAt) ? <Chip size='small' color='warning' label={text.stale} /> : '—'}</TableCell>
                        </TableRow>
                    ))}
                </TableBody>
            </Table>
        </TableContainer>
    );
};

const FilteredDirectory = ({ workspaceId, roster }: { workspaceId?: string; roster: readonly CharacterDirectoryEntry[] }) => {
    const text = useTranslation(characterRolesText);
    const selection = useBulkSelection();
    const [role, setRole] = useState<CharacterRole | ''>('');
    const visible = role === '' ? roster : roster.filter(character => character.roles?.includes(role));

    return <>
        <CharacterRolesEditor roster={roster} />
        <TextField select size='small' label={text.filter} value={role} sx={{ maxWidth: 260 }}
            onChange={event => setRole(event.target.value === '' ? '' : Number(event.target.value))}>
            <MenuItem value=''>{text.all}</MenuItem>
            {roleOptions.map(({ value, label }) => <MenuItem key={value} value={value}>{text[label]}</MenuItem>)}
        </TextField>
        {workspaceId && <CharacterRolesBulkEdit workspaceId={Guid.parse(workspaceId)} rows={visible} selection={selection} />}
        {visible.length > 0
            ? <DirectoryRows rows={visible} selection={selection} />
            : <Typography role='status' color='text.secondary'>{text.noMatches}</Typography>}
    </>;
};

/** Live character list: the observable query pushes updates without a refresh. */
export const CharacterDirectory = ({ workspaceId }: CharacterDirectoryPageProps) => {
    const { directory: text } = useTranslation(charactersText);
    const [result] = CharactersInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: workspaceId as never } : undefined);

    return <QueryState {...result} isEmpty={result.data.length === 0} emptyReason='noImport' emptySection='characters' emptyMessage={text.empty}>
        <FilteredDirectory key={workspaceId} workspaceId={workspaceId} roster={result.data} />
    </QueryState>;
};
