// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { Box, Chip, Paper, Typography } from '@mui/material';
import { MarketSource, RegisteredSources } from './Registry';
import { QueryState } from '../../../Design/QueryState';
import { FixtureChip } from '../../MarketChips';
import { useSourcesLabels } from '../useSourcesLabels';
import { useStateIcon } from '../../../Design/StateIcon';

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
    <Box sx={{ minWidth: 180, flex: '1 1 180px' }}>
        <Typography variant='caption' color='text.secondary' component='div'>{label}</Typography>
        <Typography variant='body2'>{children}</Typography>
    </Box>
);

const SourceCard = ({ source, action }: { source: MarketSource; action?: ReactNode }) => {
    const { text, format } = useSourcesLabels();
    const registry = text.registry;
    const enabledIcon = useStateIcon(source.enabled ? 'good' : 'neutral');
    const factTypes: Record<string, string> = registry.factType;
    const capabilityNames: Record<string, string> = registry.capabilityNames;
    const capabilityStates: Record<string, string> = registry.capabilityStates;
    const terms = termsKeys[source.termsStatus] ? registry.terms[termsKeys[source.termsStatus]] : source.termsStatus;
    return (
    <Paper variant='outlined' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
            <Typography variant='h6' component='h3'>{source.name}</Typography>
            {source.isFixture && <FixtureChip />}
            <Chip size='small' variant='outlined' label={factTypes[source.factType] ?? source.factType} />
            <Chip size='small' icon={enabledIcon} color={source.enabled ? 'success' : 'default'} variant={source.enabled ? 'filled' : 'outlined'} label={source.enabled ? registry.enabled : registry.disabled} />
            {!source.hasAdapter && <Chip size='small' variant='outlined' label={registry.noAdapter} />}
            <Chip size='small' variant='outlined' color={['unreviewed', 'unverified'].includes(source.termsStatus) ? 'warning' : 'default'}
                label={source.termsReviewedOn ? format.fill(registry.termsWithDate, { terms, date: source.termsReviewedOn }) : terms} />
        </Box>
        <Typography variant='body2' color='text.secondary'>{source.limitations}</Typography>
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 2 }}>
            <Fact label={registry.origin}>{source.origin}</Fact>
            <Fact label={registry.authorization}>{source.authorization}</Fact>
            <Fact label={registry.rateLimit}>{source.rateLimit}</Fact>
            <Fact label={registry.updateInterval}>{source.updateInterval}</Fact>
            <Fact label={registry.retention}>{source.retention}</Fact>
            <Fact label={registry.attribution}>{source.attribution}</Fact>
            <Fact label={registry.schemaVersion}>{source.schemaVersion}</Fact>
            <Fact label={registry.remediation}>{source.remediation}</Fact>
        </Box>
        <Box component='ul' aria-label={registry.matrix} sx={{ m: 0, pl: 2.5 }}>
            {source.capabilities.map(capability => {
                const status = 'status' in capability && typeof capability.status === 'string'
                    ? capability.status
                    : capability.implemented ? 'supported' : 'unavailable';
                return (
                    <Typography key={capability.name} component='li' variant='body2'>
                        <strong>{capabilityNames[capability.name] ?? capability.name}</strong>{' '}
                        {format.fill(registry.capability, { state: capabilityStates[status] ?? status })}{' '}
                        {capability.description}
                    </Typography>
                );
            })}
        </Box>
        {action}
    </Paper>
    );
};

/** The source policy matrix: every known source with its evidence type, policy and capabilities, enabled or not. */
export const SourcePolicyList = ({ renderAction }: SourcePolicyListProps) => {
    const { text } = useSourcesLabels();
    const [result] = RegisteredSources.use();
    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={result.data.length === 0} emptyMessage={text.registry.empty}>
            <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                {result.data.map(source => (
                    <SourceCard key={source.id} source={source} action={source.enabled && source.hasAdapter ? renderAction?.(source.id, source.isFixture) : undefined} />
                ))}
            </Box>
        </QueryState>
    );
};
