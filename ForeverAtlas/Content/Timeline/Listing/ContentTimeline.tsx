// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo, useState } from 'react';
import { Box, Link, MenuItem, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { AllAnnouncements, ContentAnnouncement, ContentTimelineEntry, Timeline } from './Listing';
import { ContentFactStatus } from '../../ContentFactStatus';
import { FactStatusChip, FixtureChip } from '../../FactStatusChip';
import { factKindLabels, factStatusLabels, formatInstant } from '../../labels';
import { QueryState } from '../../../Design/QueryState';

export interface ContentTimelineProps {
    onOpenFact: (factId: string) => void;
}

const all = '__all';

/** The instant a fact is placed at: effective, else proposed, else when its source was published. */
const placedAt = (fact: ContentTimelineEntry, source?: ContentAnnouncement): number =>
    new Date(fact.effectiveAt ?? fact.proposedEffectiveAt ?? source?.publishedAt ?? source?.observedAt ?? 0).getTime();

/** A source link is shown as a link only when it is a real web address; fixture links are plain text. */
export const SourceLink = ({ source }: { source?: ContentAnnouncement }) => {
    if (!source) return <>Unknown source</>;
    return source.isFixture
        ? <span title={source.sourceUrl}>{source.headlineKey}</span>
        : <Link href={source.sourceUrl} target='_blank' rel='noopener noreferrer'>{source.headlineKey}</Link>;
};

/** Live content timeline with filters. Tentative facts are listed but marked; they drive nothing until verified. */
export const ContentTimeline = ({ onOpenFact }: ContentTimelineProps) => {
    const [facts] = Timeline.use();
    const [announcements] = AllAnnouncements.use();
    const [region, setRegion] = useState(all);
    const [ruleset, setRuleset] = useState(all);
    const [status, setStatus] = useState<string>(all);
    const [search, setSearch] = useState('');

    const sources = useMemo(() => new Map(announcements.data.map(a => [a.id.toString(), a])), [announcements.data]);
    const regions = useMemo(() => [...new Set(announcements.data.map(a => a.region))].sort(), [announcements.data]);
    const rulesets = useMemo(() => [...new Set(announcements.data.map(a => a.ruleset))].sort(), [announcements.data]);

    const rows = useMemo(() => {
        const needle = search.trim().toLowerCase();
        return facts.data
            .map(fact => ({ fact, source: sources.get(fact.announcementId.toString()) }))
            .filter(({ fact, source }) =>
                (region === all || source?.region === region) &&
                (ruleset === all || source?.ruleset === ruleset) &&
                (status === all || fact.status === Number(status)) &&
                (!needle || fact.assertion.toLowerCase().includes(needle) || (source?.headlineKey.toLowerCase().includes(needle) ?? false) ||
                    fact.subjects.some(subject => subject.key.toLowerCase().includes(needle))))
            .sort((a, b) => placedAt(b.fact, b.source) - placedAt(a.fact, a.source));
    }, [facts.data, sources, region, ruleset, status, search]);

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap' }}>
                <TextField size='small' label='Search' value={search} onChange={e => setSearch(e.target.value)} sx={{ minWidth: 220 }} />
                <TextField select size='small' label='Region' value={region} onChange={e => setRegion(e.target.value)} sx={{ minWidth: 140 }}>
                    <MenuItem value={all}>All regions</MenuItem>
                    {regions.map(value => <MenuItem key={value} value={value}>{value}</MenuItem>)}
                </TextField>
                <TextField select size='small' label='Ruleset' value={ruleset} onChange={e => setRuleset(e.target.value)} sx={{ minWidth: 140 }}>
                    <MenuItem value={all}>All rulesets</MenuItem>
                    {rulesets.map(value => <MenuItem key={value} value={value}>{value}</MenuItem>)}
                </TextField>
                <TextField select size='small' label='Status' value={status} onChange={e => setStatus(e.target.value)} sx={{ minWidth: 150 }}>
                    <MenuItem value={all}>All statuses</MenuItem>
                    {(Object.entries(factStatusLabels) as [string, string][]).map(([value, label]) => <MenuItem key={value} value={value}>{label}</MenuItem>)}
                </TextField>
            </Box>
            <QueryState
                isPerforming={facts.isPerforming} hasData={facts.hasData} isAuthorized={facts.isAuthorized} isSuccess={facts.isSuccess}
                isEmpty={facts.data.length === 0}
                emptyMessage='No content facts yet. Record a source link and propose a fact, or load the fixture to explore.'>
                {rows.length === 0 ? <Typography color='text.secondary'>No facts match these filters.</Typography> : (
                    <TableContainer component={Paper} variant='outlined'>
                        <Table size='small' aria-label='Content timeline'>
                            <TableHead>
                                <TableRow>
                                    {['Effective (UTC)', 'Status', 'Kind', 'Assertion', 'Scope', 'Source', 'Published'].map(h => <TableCell key={h}>{h}</TableCell>)}
                                </TableRow>
                            </TableHead>
                            <TableBody>
                                {rows.map(({ fact, source }) => {
                                    const id = fact.id.toString();
                                    const tentativeDate = fact.status === ContentFactStatus.tentative && fact.proposedEffectiveAt != null;
                                    return (
                                        <TableRow key={id} hover tabIndex={0} sx={{ cursor: 'pointer' }} onClick={() => onOpenFact(id)} onKeyDown={e => { if (e.key === 'Enter') onOpenFact(id); }}>
                                            <TableCell sx={{ whiteSpace: 'nowrap' }}>
                                                {tentativeDate ? `${formatInstant(fact.proposedEffectiveAt)} (proposed)` : formatInstant(fact.effectiveAt)}
                                                {fact.previousEffectiveAt != null && <Typography variant='caption' color='text.secondary' component='div'>was {formatInstant(fact.previousEffectiveAt)}</Typography>}
                                            </TableCell>
                                            <TableCell><FactStatusChip status={fact.status} /></TableCell>
                                            <TableCell>{factKindLabels[fact.kind] ?? 'Unknown'}</TableCell>
                                            <TableCell>
                                                <Box sx={{ display: 'flex', gap: 1, alignItems: 'center' }}>{fact.assertion}{fact.isFixture && <FixtureChip />}</Box>
                                            </TableCell>
                                            <TableCell>{source ? `${source.region} · ${source.ruleset}` : 'Unknown'}</TableCell>
                                            <TableCell onClick={e => e.stopPropagation()}><SourceLink source={source} /></TableCell>
                                            <TableCell sx={{ whiteSpace: 'nowrap' }}>{formatInstant(source?.publishedAt)}</TableCell>
                                        </TableRow>
                                    );
                                })}
                            </TableBody>
                        </Table>
                    </TableContainer>
                )}
            </QueryState>
        </Box>
    );
};
