// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import { Message, ProgressSpinner, Tag } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { designText } from '../../../Design/designText';
import { ImpactForFact, ImpactNode } from './Graph';
import { ImpactRelationKind } from '../ImpactRelationKind';
import { ContentSubjectKind } from '../../ContentSubjectKind';
import { subjectKindLabels } from '../../labels';
import { contentText, ContentText } from '../../contentText';
import '../../ContentReadViews.css';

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
        <li className='content-impact-node'>
            <div>
                <p className='content-read-body'>{node.name ?? impact.notInCatalog}</p>
                <span className='content-impact-key content-read-secondary'>{node.key}</span>
            </div>
            <Tag
                className={node.distance === 0 ? 'content-read-tag content-read-tag--primary' : 'content-read-tag content-read-tag--outline'}
                rounded
                value={distanceLabel(impact, node.distance)}
            />
        </li>
    );
};

/** What a fact touches: the subjects it names and those reached through catalog relations, grouped by type. */
export const ContentImpactView = ({ factId }: { factId: string }) => {
    const { labels, impact: text } = useTranslation(contentText);
    const { query } = useTranslation(designText);
    const [result] = ImpactForFact.use({ factId: Guid.parse(factId) });
    const { data, isAuthorized, isPerforming, isSuccess } = result;
    // Match the existing view: refuse first, and keep rendering cached data during a refresh.
    if (!isAuthorized) return <div role='alert'><Message className='content-read-message' severity='warn' text={query.unauthorized} live={false} /></div>;
    if (!isPerforming && !isSuccess) return <Message className='content-read-message' severity='error' text={query.failure} />;
    // The singleton proxy starts with a truthy empty object, not a graph.
    const impact = data?.factId ? data : undefined;
    if (isPerforming && !impact) return <ProgressSpinner className='content-impact-loading' aria-label={query.loading} />;
    if (!impact) return <p className='content-read-secondary' role='status'>{text.missing ?? query.empty}</p>;

    const subjectKinds = subjectKindLabels(labels.subjectKind);
    const relations = relationLabels(text.relations);
    const groups = groupsOf(text.groups);
    const names = new Map(impact.nodes.map(node => [`${node.kind}:${node.key}`, node.name ?? node.key]));

    return (
        <div className='content-read-stack'>
            <div role='alert'>
                <Message
                    className='content-read-message'
                    severity={impact.needsRecalculation ? 'info' : 'warn'}
                    text={impact.needsRecalculation ? text.verified : text.notVerified}
                    live={false}
                />
            </div>
            <div className='content-read-summary'>
                <p className='content-read-body content-read-secondary'>{fillTemplate(text.relationsFrom, { label: impact.catalogLabel })}</p>
                {impact.catalogIsFixture && <Tag className='content-read-tag content-read-tag--outline' rounded severity='warn' value={text.fixture} />}
            </div>
            {impact.unknownSubjects > 0 && (
                <div role='alert'>
                    <Message className='content-read-message' severity='warn' text={fillTemplate(text.unknownSubjects, { count: impact.unknownSubjects })} live={false} />
                </div>
            )}
            <div className='content-impact-groups'>
                {groups.map(group => {
                    const nodes = impact.nodes.filter(node => node.kind === group.kind);
                    return (
                        <Surface key={group.kind} className='content-read-surface content-read-padded content-impact-group'>
                            <h4 className='content-read-overline'>{group.title} ({nodes.length})</h4>
                            {nodes.length === 0
                                ? <p className='content-read-body content-read-secondary'>{text.noneReached}</p>
                                : <ul className='content-read-list' role='list'>{nodes.map(node => <NodeRow key={node.key} node={node} />)}</ul>}
                        </Surface>
                    );
                })}
            </div>
            {impact.edges.length > 0 && (
                <Surface className='content-read-surface content-impact-table-scroll' role='region' tabIndex={0} aria-label={text.relationsWalked}>
                    <table className='content-impact-table' aria-label={text.relationsWalked}>
                        <thead>
                            <tr>{[text.from, text.relation, text.to].map(h => <th key={h} scope='col'>{h}</th>)}</tr>
                        </thead>
                        <tbody>
                            {impact.edges.map(edge => (
                                <tr key={`${edge.from}>${edge.to}>${edge.relation}`}>
                                    <th scope='row'>{subjectKinds[edge.fromKind]}: {names.get(`${edge.fromKind}:${edge.from}`) ?? edge.from}</th>
                                    <td>{relations[edge.relation] ?? text.relations.fallback}</td>
                                    <td>{subjectKinds[edge.toKind]}: {names.get(`${edge.toKind}:${edge.to}`) ?? edge.to}</td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                </Surface>
            )}
        </div>
    );
};
