// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState, ReactNode } from 'react';
import { Surface } from '@cratis/components/Common';
import { Tag } from '@cratis/components/Display';
import { MarketSource, RegisteredSources } from './Registry';
import { QueryState } from '../../../Design/QueryState';
import { FixtureChip } from '../../MarketChips';
import { useSourcesLabels } from '../useSourcesLabels';
import { useStateIcon } from '../../../Design/StateIcon';
import { useScrollToAnchor } from '../../../Design/useScrollToAnchor';
import type { SectionSign } from '../../../Design/fold';
import { SectionSignTag } from '../../../Design/SectionSignTag';
import { SourceAttentionContext } from './sourceAttention';
import '../SourcesViews.css';

export interface SourcePolicyListProps {
    /** Action shown for a source that is enabled and has an adapter, such as a refresh button. */
    renderAction?: (providerId: string, isFixture: boolean) => ReactNode;
}

const termsKeys: Record<string, 'notApplicable' | 'reviewed' | 'unreviewed' | 'unverified'> = {
    'not-applicable': 'notApplicable',
    'reviewed': 'reviewed',
    'unreviewed': 'unreviewed',
    'unverified': 'unverified',
};

const Fact = ({ label, children }: { label: string; children: ReactNode }) => (
    <div className='sources-fact'>
        <div className='sources-muted-caption'>{label}</div>
        <div>{children}</div>
    </div>
);

const SourceCard = ({ source, action }: { source: MarketSource; action?: ReactNode }) => {
    const { text, format } = useSourcesLabels();
    const registry = text.registry;
    const enabledIcon = useStateIcon(source.enabled ? 'good' : 'neutral');
    const factTypes: Record<string, string> = registry.factType;
    const capabilityNames: Record<string, string> = registry.capabilityNames;
    const capabilityStates: Record<string, string> = registry.capabilityStates;
    const terms = termsKeys[source.termsStatus] ? registry.terms[termsKeys[source.termsStatus]] : source.termsStatus;
    const [sign, setSign] = useState<SectionSign>();
    return (
    <Surface className='sources-card'>
    <details id={`source-${source.id}`} className='sources-card__section'>
        <summary className='sources-row sources-card__summary'>
            <h3 className='sources-heading'>{source.name}</h3>
            {source.isFixture && <FixtureChip />}
            <Tag rounded severity='secondary' value={factTypes[source.factType] ?? source.factType} />
            <Tag rounded icon={enabledIcon} severity={source.enabled ? 'success' : 'secondary'} value={source.enabled ? registry.enabled : registry.disabled} />
            {!source.hasAdapter && <Tag rounded severity='secondary' value={registry.noAdapter} />}
            <Tag rounded severity={['unreviewed', 'unverified'].includes(source.termsStatus) ? 'warn' : 'secondary'}
                value={source.termsReviewedOn ? format.fill(registry.termsWithDate, { terms, date: source.termsReviewedOn }) : terms} />
            <SectionSignTag sign={sign} />
        </summary>
        <div className='sources-card__body'>
        <p className='sources-text sources-muted'>{source.limitations}</p>
        <details>
            <summary className='sources-card__summary'>{registry.details}</summary>
            <div className='sources-card__facts'>
                <Fact label={registry.origin}>{source.origin}</Fact>
                <Fact label={registry.authorization}>{source.authorization}</Fact>
                <Fact label={registry.rateLimit}>{source.rateLimit}</Fact>
                <Fact label={registry.updateInterval}>{source.updateInterval}</Fact>
                <Fact label={registry.retention}>{source.retention}</Fact>
                <Fact label={registry.attribution}>{source.attribution}</Fact>
                <Fact label={registry.schemaVersion}>{source.schemaVersion}</Fact>
                <Fact label={registry.remediation}>{source.remediation}</Fact>
            </div>
            <ul className='sources-card__capabilities' aria-label={registry.matrix}>
                {source.capabilities.map(capability => {
                    const status = 'status' in capability && typeof capability.status === 'string'
                        ? capability.status
                        : capability.implemented ? 'supported' : 'unavailable';
                    return (
                        <li key={capability.name}>
                            <strong>{capabilityNames[capability.name] ?? capability.name}</strong>{' '}
                            {format.fill(registry.capability, { state: capabilityStates[status] ?? status })}{' '}
                            {capability.description}
                        </li>
                    );
                })}
            </ul>
        </details>
        <SourceAttentionContext.Provider value={setSign}>{action}</SourceAttentionContext.Provider>
        </div>
    </details>
    </Surface>
    );
};

/** The source policy matrix: every known source with its evidence type, policy and capabilities, enabled or not. */
export const SourcePolicyList = ({ renderAction }: SourcePolicyListProps) => {
    const { text } = useSourcesLabels();
    const [result] = RegisteredSources.use();
    // A link to #source-<id> opens that source.
    useScrollToAnchor();
    return (
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={result.data.length === 0} emptyMessage={text.registry.empty}>
            <div className='sources-cards'>
                {result.data.map(source => (
                    <SourceCard key={source.id} source={source} action={source.enabled && source.hasAdapter ? renderAction?.(source.id, source.isFixture) : undefined} />
                ))}
            </div>
        </QueryState>
    );
};
