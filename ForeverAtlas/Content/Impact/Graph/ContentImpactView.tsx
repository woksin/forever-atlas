// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { ImpactForFact, ImpactNode } from './Graph';
import { ImpactRelationKind } from '../ContentImpactRelation';
import { ContentSubjectKind } from '../../ContentSubjectKind';
import { subjectKindLabels } from '../../labels';
import { QueryState } from '../../../Design/QueryState';

const relationLabels: Record<ImpactRelationKind, string> = {
    [ImpactRelationKind.inputOf]: 'is an input of',
    [ImpactRelationKind.produces]: 'produces',
    [ImpactRelationKind.partOfProfession]: 'belongs to',
    [ImpactRelationKind.obtainedFrom]: 'is obtained from',
    [ImpactRelationKind.yields]: 'yields',
    [ImpactRelationKind.consumes]: 'uses',
    [ImpactRelationKind.unlocks]: 'unlocks',
};

const groups: { kind: ContentSubjectKind; title: string }[] = [
    { kind: ContentSubjectKind.item, title: 'Items' },
    { kind: ContentSubjectKind.recipe, title: 'Recipes' },
    { kind: ContentSubjectKind.profession, title: 'Professions' },
    { kind: ContentSubjectKind.activity, title: 'Activities' },
    { kind: ContentSubjectKind.contentKey, title: 'Content' },
];

const distanceLabel = (distance: number) => (distance === 0 ? 'Named by the fact' : distance === 1 ? '1 step away' : `${distance} steps away`);

const NodeRow = ({ node }: { node: ImpactNode }) => (
    <Box sx={{ display: 'flex', justifyContent: 'space-between', gap: 1, alignItems: 'baseline', py: 0.5 }}>
        <Box>
            <Typography variant='body2'>{node.name ?? 'Not in the catalog'}</Typography>
            <Typography variant='caption' color='text.secondary' sx={{ wordBreak: 'break-all' }}>{node.key}</Typography>
        </Box>
        <Chip size='small' variant={node.distance === 0 ? 'filled' : 'outlined'} color={node.distance === 0 ? 'primary' : 'default'} label={distanceLabel(node.distance)} />
    </Box>
);

/** What a fact touches: the subjects it names and those reached through catalog relations, grouped by type. */
export const ContentImpactView = ({ factId }: { factId: string }) => {
    const [result] = ImpactForFact.use({ factId: Guid.parse(factId) });
    const impact = result.data;
    const names = new Map((impact?.nodes ?? []).map(node => [`${node.kind}:${node.key}`, node.name ?? node.key]));

    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!impact} emptyMessage='This fact does not exist.'>
            {impact && (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                    {impact.needsRecalculation
                        ? <Alert severity='info'>This fact is verified. Plans and forecasts that involve the subjects below need recalculation; existing plans are left as they are.</Alert>
                        : <Alert severity='warning'>This fact is not verified. The subjects below are what it would touch; it drives no plans or forecasts.</Alert>}
                    <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                        <Typography variant='body2' color='text.secondary'>Relations from: {impact.catalogLabel}</Typography>
                        {impact.catalogIsFixture && <Chip size='small' variant='outlined' color='warning' label='Fixture' />}
                    </Box>
                    {impact.unknownSubjects > 0 && (
                        <Alert severity='warning'>{impact.unknownSubjects} subject(s) named by this fact are not in the catalog, so their impact is unknown, not empty.</Alert>
                    )}
                    <Box sx={{ display: 'flex', gap: 2, flexWrap: 'wrap', alignItems: 'flex-start' }}>
                        {groups.map(group => {
                            const nodes = impact.nodes.filter(node => node.kind === group.kind);
                            return (
                                <Paper key={group.kind} variant='outlined' sx={{ p: 2, flex: '1 1 220px' }}>
                                    <Typography variant='overline' color='text.secondary'>{group.title} ({nodes.length})</Typography>
                                    {nodes.length === 0
                                        ? <Typography variant='body2' color='text.secondary'>None reached</Typography>
                                        : nodes.map(node => <NodeRow key={node.key} node={node} />)}
                                </Paper>
                            );
                        })}
                    </Box>
                    {impact.edges.length > 0 && (
                        <TableContainer component={Paper} variant='outlined'>
                            <Table size='small' aria-label='Relations walked'>
                                <TableHead>
                                    <TableRow>{['From', 'Relation', 'To'].map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                                </TableHead>
                                <TableBody>
                                    {impact.edges.map(edge => (
                                        <TableRow key={`${edge.from}>${edge.to}>${edge.relation}`}>
                                            <TableCell>{subjectKindLabels[edge.fromKind]}: {names.get(`${edge.fromKind}:${edge.from}`) ?? edge.from}</TableCell>
                                            <TableCell>{relationLabels[edge.relation] ?? 'relates to'}</TableCell>
                                            <TableCell>{subjectKindLabels[edge.toKind]}: {names.get(`${edge.toKind}:${edge.to}`) ?? edge.to}</TableCell>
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
