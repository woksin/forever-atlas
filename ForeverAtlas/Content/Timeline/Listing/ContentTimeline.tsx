// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { Box, Button, Link, MenuItem, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { AllAnnouncements, ContentAnnouncement, ContentTimelineEntry, Timeline } from './Listing';
import { ContentFactStatus } from '../../ContentFactStatus';
import { FactStatusChip, FixtureChip } from '../../FactStatusChip';
import { factKindLabels, factStatusLabels, formatInstant } from '../../labels';
import { contentText } from '../../contentText';
import { QueryState } from '../../../Design/QueryState';
import { scrollTableSx, stackedFormSx } from '../../../Design/responsive';

export interface ContentTimelineProps {
    onOpenFact: (factId: string) => void;
}

const all = '__all';

/** The instant a fact is placed at: effective, else proposed, else when its source was published. */
const placedAt = (fact: ContentTimelineEntry, source?: ContentAnnouncement): number =>
    new Date(fact.effectiveAt ?? fact.proposedEffectiveAt ?? source?.publishedAt ?? source?.observedAt ?? 0).getTime();

/** A source link is shown as a link only when it is a real web address; fixture links are plain text. */
export const SourceLink = ({ source }: { source?: ContentAnnouncement }) => {
    const { timeline } = useTranslation(contentText);
    if (!source) return <>{timeline.unknownSource}</>;
    return source.isFixture
        ? <span title={source.sourceUrl}>{source.headlineKey}</span>
        : <Link href={source.sourceUrl} target='_blank' rel='noopener noreferrer'>{source.headlineKey}</Link>;
};

/** Live content timeline with filters. Tentative facts are listed but marked; they drive nothing until verified. */
export const ContentTimeline = ({ onOpenFact }: ContentTimelineProps) => {
    const { common, labels, timeline: text } = useTranslation(contentText);
    const kinds = factKindLabels(labels.factKind);
    const statuses = factStatusLabels(labels.factStatus);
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
            <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap', ...stackedFormSx }}>
                <TextField size='small' label={text.search} value={search} onChange={e => setSearch(e.target.value)} sx={{ minWidth: 220 }} />
                <TextField select size='small' label={text.region} value={region} onChange={e => setRegion(e.target.value)} sx={{ minWidth: 140 }}>
                    <MenuItem value={all}>{text.allRegions}</MenuItem>
                    {regions.map(value => <MenuItem key={value} value={value}>{value}</MenuItem>)}
                </TextField>
                <TextField select size='small' label={text.ruleset} value={ruleset} onChange={e => setRuleset(e.target.value)} sx={{ minWidth: 140 }}>
                    <MenuItem value={all}>{text.allRulesets}</MenuItem>
                    {rulesets.map(value => <MenuItem key={value} value={value}>{value}</MenuItem>)}
                </TextField>
                <TextField select size='small' label={text.status} value={status} onChange={e => setStatus(e.target.value)} sx={{ minWidth: 150 }}>
                    <MenuItem value={all}>{text.allStatuses}</MenuItem>
                    {(Object.entries(statuses) as [string, string][]).map(([value, label]) => <MenuItem key={value} value={value}>{label}</MenuItem>)}
                </TextField>
            </Box>
            <QueryState
                isPerforming={facts.isPerforming} hasData={facts.hasData} isAuthorized={facts.isAuthorized} isSuccess={facts.isSuccess}
                isEmpty={facts.data.length === 0}
                emptyMessage={text.empty}>
                {rows.length === 0 ? <Typography color='text.secondary'>{text.noMatch}</Typography> : (
                    <TableContainer component={Paper} variant='outlined'>
                        <Table size='small' aria-label={text.tableLabel} sx={scrollTableSx}>
                            <TableHead>
                                <TableRow>
                                    {[text.effectiveUtc, text.status, text.kind, text.assertion, text.scope, text.source, text.published].map(h => <TableCell key={h}>{h}</TableCell>)}
                                </TableRow>
                            </TableHead>
                            <TableBody>
                                {rows.map(({ fact, source }) => {
                                    const id = fact.id.toString();
                                    const tentativeDate = fact.status === ContentFactStatus.tentative && fact.proposedEffectiveAt != null;
                                    return (
                                        <TableRow key={id} hover>
                                            <TableCell sx={{ whiteSpace: 'nowrap' }}>
                                                {tentativeDate ? fillTemplate(text.proposedDate, { date: formatInstant(fact.proposedEffectiveAt, common.unknown) }) : formatInstant(fact.effectiveAt, common.unknown)}
                                                {fact.previousEffectiveAt != null && <Typography variant='caption' color='text.secondary' component='div'>{fillTemplate(text.was, { date: formatInstant(fact.previousEffectiveAt, common.unknown) })}</Typography>}
                                            </TableCell>
                                            <TableCell><FactStatusChip status={fact.status} /></TableCell>
                                            <TableCell>{kinds[fact.kind] ?? common.unknown}</TableCell>
                                            <TableCell>
                                                <Box sx={{ display: 'flex', gap: 1, alignItems: 'center' }}>
                                                    <Button size='small' sx={{ textAlign: 'left', textTransform: 'none' }} onClick={() => onOpenFact(id)}>{fact.assertion}</Button>
                                                    {fact.isFixture && <FixtureChip />}
                                                </Box>
                                            </TableCell>
                                            <TableCell>{source ? `${source.region} · ${source.ruleset}` : common.unknown}</TableCell>
                                            <TableCell><SourceLink source={source} /></TableCell>
                                            <TableCell sx={{ whiteSpace: 'nowrap' }}>{formatInstant(source?.publishedAt, common.unknown)}</TableCell>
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
