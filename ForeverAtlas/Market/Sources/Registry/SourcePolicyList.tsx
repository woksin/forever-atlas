// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { Box, Chip, Paper, Typography } from '@mui/material';
import { MarketSource, RegisteredSources } from './Registry';
import { QueryState } from '../../../Design/QueryState';
import { FixtureChip } from '../../MarketChips';

export interface SourcePolicyListProps {
    /** Action shown for a source that is enabled and has an adapter, such as a refresh button. */
    renderAction?: (providerId: string, isFixture: boolean) => ReactNode;
}

const factTypeLabel: Record<string, string> = {
    official: 'Official',
    observed: 'Observed by you',
    community: 'Community observed',
    fixture: 'Synthetic fixture',
    manual: 'Manual',
    estimated: 'Estimated',
    inferred: 'Inferred',
};

const termsLabel: Record<string, string> = {
    'not-applicable': 'No third-party terms',
    'reviewed': 'Terms reviewed',
    'unreviewed': 'Terms not reviewed',
};

const Fact = ({ label, children }: { label: string; children: ReactNode }) => (
    <Box sx={{ minWidth: 180, flex: '1 1 180px' }}>
        <Typography variant='caption' color='text.secondary' component='div'>{label}</Typography>
        <Typography variant='body2'>{children}</Typography>
    </Box>
);

const SourceCard = ({ source, action }: { source: MarketSource; action?: ReactNode }) => (
    <Paper variant='outlined' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
            <Typography variant='h6' component='h3'>{source.name}</Typography>
            {source.isFixture && <FixtureChip />}
            <Chip size='small' variant='outlined' label={factTypeLabel[source.factType] ?? source.factType} />
            <Chip size='small' color={source.enabled ? 'success' : 'default'} variant={source.enabled ? 'filled' : 'outlined'} label={source.enabled ? 'Enabled' : 'Disabled'} />
            {!source.hasAdapter && <Chip size='small' variant='outlined' label='No adapter yet' />}
            <Chip size='small' variant='outlined' color={source.termsStatus === 'unreviewed' ? 'warning' : 'default'}
                label={source.termsReviewedOn ? `${termsLabel[source.termsStatus] ?? source.termsStatus} ${source.termsReviewedOn}` : (termsLabel[source.termsStatus] ?? source.termsStatus)} />
        </Box>
        <Typography variant='body2' color='text.secondary'>{source.limitations}</Typography>
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 2 }}>
            <Fact label='Origin'>{source.origin}</Fact>
            <Fact label='Authorization'>{source.authorization}</Fact>
            <Fact label='Rate limit'>{source.rateLimit}</Fact>
            <Fact label='Update interval'>{source.updateInterval}</Fact>
            <Fact label='Retention'>{source.retention}</Fact>
            <Fact label='Attribution'>{source.attribution}</Fact>
            <Fact label='Schema version'>{source.schemaVersion}</Fact>
            <Fact label='To use or repair'>{source.remediation}</Fact>
        </Box>
        <Box component='ul' sx={{ m: 0, pl: 2.5 }}>
            {source.capabilities.map(capability => (
                <Typography key={capability.name} component='li' variant='body2'>
                    <strong>{capability.name}</strong> — {capability.implemented ? 'implemented' : 'not implemented'}. {capability.description}
                </Typography>
            ))}
        </Box>
        {action}
    </Paper>
);

/** The source policy matrix: every known source with its evidence type, policy and capabilities, enabled or not. */
export const SourcePolicyList = ({ renderAction }: SourcePolicyListProps) => {
    const [result] = RegisteredSources.use();
    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={result.data.length === 0} emptyMessage='No sources are registered.'>
            <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                {result.data.map(source => (
                    <SourceCard key={source.id} source={source} action={source.enabled && source.hasAdapter ? renderAction?.(source.id, source.isFixture) : undefined} />
                ))}
            </Box>
        </QueryState>
    );
};
