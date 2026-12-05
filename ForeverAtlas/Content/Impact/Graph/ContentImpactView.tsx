// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { Alert, Box, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { ImpactForFact, ImpactNode } from './Graph';
import { ImpactRelationKind } from '../ImpactRelationKind';
import { ContentSubjectKind } from '../../ContentSubjectKind';
import { subjectKindLabels } from '../../labels';
import { contentText, ContentText } from '../../contentText';
import { QueryState } from '../../../Design/QueryState';
import { panelPadding, scrollTableSx } from '../../../Design/responsive';

const relationLabels = (text: ContentText['impact']['relations']): Record<ImpactRelationKind, string> => ({
    [ImpactRelationKind.inputOf]: text.inputOf,
    [ImpactRelationKind.produces]: text.produces,
    [ImpactRelationKind.partOfProfession]: text.partOfProfession,
    [ImpactRelationKind.obtainedFrom]: text.obtainedFrom,
    [ImpactRelationKind.yields]: text.yields,
    [ImpactRelationKind.consumes]: text.consumes,
    [ImpactRelationKind.unlocks]: text.unlocks,
});

const groupsOf = (text: ContentText['impact']['groups']): { kind: ContentSubjectKind; title: string }[] => [
    { kind: ContentSubjectKind.item, title: text.items },
    { kind: ContentSubjectKind.recipe, title: text.recipes },
    { kind: ContentSubjectKind.profession, title: text.professions },
    { kind: ContentSubjectKind.activity, title: text.activities },
    { kind: ContentSubjectKind.contentKey, title: text.content },
];

const distanceLabel = (text: ContentText['impact'], distance: number) => (distance === 0 ? text.namedByFact : distance === 1 ? text.oneStep : fillTemplate(text.steps, { distance }));

const NodeRow = ({ node }: { node: ImpactNode }) => {
    const { impact } = useTranslation(contentText);
    return (
    <Box sx={{ display: 'flex', justifyContent: 'space-between', gap: 1, alignItems: 'baseline', py: 0.5 }}>
        <Box>
            <Typography variant='body2'>{node.name ?? impact.notInCatalog}</Typography>
            <Typography variant='caption' color='text.secondary' sx={{ wordBreak: 'break-all' }}>{node.key}</Typography>
        </Box>
        <Chip size='small' variant={node.distance === 0 ? 'filled' : 'outlined'} color={node.distance === 0 ? 'primary' : 'default'} label={distanceLabel(impact, node.distance)} />
    </Box>
    );
};

/** What a fact touches: the subjects it names and those reached through catalog relations, grouped by type. */
export const ContentImpactView = ({ factId }: { factId: string }) => {
    const { labels, impact: text } = useTranslation(contentText);
    const subjectKinds = subjectKindLabels(labels.subjectKind);
    const relations = relationLabels(text.relations);
    const groups = groupsOf(text.groups);
    const [result] = ImpactForFact.use({ factId: Guid.parse(factId) });
    const impact = result.data;
    const names = new Map((impact?.nodes ?? []).map(node => [`${node.kind}:${node.key}`, node.name ?? node.key]));

    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!impact} emptyMessage={text.missing}>
            {impact && (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                    {impact.needsRecalculation
                        ? <Alert severity='info'>{text.verified}</Alert>
                        : <Alert severity='warning'>{text.notVerified}</Alert>}
                    <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                        <Typography variant='body2' color='text.secondary'>{fillTemplate(text.relationsFrom, { label: impact.catalogLabel })}</Typography>
                        {impact.catalogIsFixture && <Chip size='small' variant='outlined' color='warning' label={text.fixture} />}
                    </Box>
                    {impact.unknownSubjects > 0 && (
                        <Alert severity='warning'>{fillTemplate(text.unknownSubjects, { count: impact.unknownSubjects })}</Alert>
                    )}
                    <Box sx={{ display: 'flex', gap: 2, flexWrap: 'wrap', alignItems: 'flex-start' }}>
                        {groups.map(group => {
                            const nodes = impact.nodes.filter(node => node.kind === group.kind);
                            return (
                                <Paper key={group.kind} variant='outlined' sx={{ p: panelPadding, flex: '1 1 220px' }}>
                                    <Typography variant='overline' color='text.secondary'>{group.title} ({nodes.length})</Typography>
                                    {nodes.length === 0
                                        ? <Typography variant='body2' color='text.secondary'>{text.noneReached}</Typography>
                                        : nodes.map(node => <NodeRow key={node.key} node={node} />)}
                                </Paper>
                            );
                        })}
                    </Box>
                    {impact.edges.length > 0 && (
                        <TableContainer component={Paper} variant='outlined'>
                            <Table size='small' aria-label={text.relationsWalked} sx={scrollTableSx}>
                                <TableHead>
                                    <TableRow>{[text.from, text.relation, text.to].map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                                </TableHead>
                                <TableBody>
                                    {impact.edges.map(edge => (
                                        <TableRow key={`${edge.from}>${edge.to}>${edge.relation}`}>
                                            <TableCell component='th' scope='row'>{subjectKinds[edge.fromKind]}: {names.get(`${edge.fromKind}:${edge.from}`) ?? edge.from}</TableCell>
                                            <TableCell>{relations[edge.relation] ?? text.relations.fallback}</TableCell>
                                            <TableCell>{subjectKinds[edge.toKind]}: {names.get(`${edge.toKind}:${edge.to}`) ?? edge.to}</TableCell>
                                        </TableRow>
                                    ))}
                                </TableBody>
                            </Table>
                        </TableContainer>
                    )}
                </Box>
            )}
        </QueryState>
    );
};
