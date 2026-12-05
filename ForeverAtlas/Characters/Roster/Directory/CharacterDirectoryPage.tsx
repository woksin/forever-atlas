// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useNavigate } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow } from '@mui/material';
import { CharactersInWorkspace } from './Directory';
import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';
import { QueryState } from '../../../Design/QueryState';
import { formatRelative, isStale } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { charactersText } from '../../charactersText';

export interface CharacterDirectoryPageProps {
    workspaceId?: string;
}

/** Live character list: the observable query pushes updates without a refresh. */
export const CharacterDirectory = ({ workspaceId }: CharacterDirectoryPageProps) => {
    const { directory: text } = useTranslation(charactersText);
    const format = useMessageFormat();
    const navigate = useNavigate();
    const [result] = CharactersInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: workspaceId as never } : undefined);

    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={result.data.length === 0} emptyMessage={text.empty}>
            <TableContainer component={Paper} variant='outlined'>
                <Table size='small' aria-label={text.ariaLabel}>
                    <TableHead>
                        <TableRow>
                            {[text.name, text.class, text.level, text.faction, text.regionRuleset, text.lastObserved, text.bank, text.stale].map(h => <TableCell key={h}>{h}</TableCell>)}
                        </TableRow>
                    </TableHead>
                    <TableBody>
                        {result.data.map(c => (
                            <TableRow key={c.id.toString()} hover tabIndex={0} sx={{ cursor: 'pointer' }} onClick={() => navigate(`/characters/${c.id}`)} onKeyDown={e => { if (e.key === 'Enter') navigate(`/characters/${c.id}`); }}>
                                <TableCell>{c.name}</TableCell>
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
        </QueryState>
    );
};
