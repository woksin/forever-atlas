// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Chip, Tooltip } from '@mui/material';
import { Freshness } from './Freshness';
import { formatDateTime, freshnessOf } from './marketFormat';
import { formatRelative } from '../Design/format';

const freshnessLabel: Record<Freshness, string> = {
    [Freshness.Fresh]: 'Fresh',
    [Freshness.Aging]: 'Aging',
    [Freshness.Stale]: 'Stale',
    [Freshness.Unknown]: 'Unknown',
};

const freshnessColor: Record<Freshness, 'success' | 'warning' | 'error' | 'default'> = {
    [Freshness.Fresh]: 'success',
    [Freshness.Aging]: 'warning',
    [Freshness.Stale]: 'error',
    [Freshness.Unknown]: 'default',
};

const inferredFactType = 'inferred';

/**
 * Age of an observation with its state in words, so the state never depends on colour alone.
 * An inferred time is the latest the value can have been observed, so it is never shown as fresh.
 */
export const FreshnessChip = ({ observedAt, factType }: { observedAt: Date | string | undefined; factType?: string }) => {
    const isUpperBound = factType === inferredFactType;
    const byAge = freshnessOf(observedAt);
    const freshness = isUpperBound && byAge === Freshness.Fresh ? Freshness.Aging : byAge;
    return (
        <Tooltip title={isUpperBound ? `Observed no later than ${formatDateTime(observedAt)} (file time; the scan may be older)` : `Observed ${formatDateTime(observedAt)}`}>
            <Chip
                size='small'
                variant={freshness === Freshness.Unknown ? 'outlined' : 'filled'}
                color={freshnessColor[freshness]}
                label={observedAt ? `${freshnessLabel[freshness]} · ${formatRelative(observedAt)}` : 'Never observed'}
            />
        </Tooltip>
    );
};

const confidenceText: Record<string, { label: string; color: 'success' | 'warning' | 'default'; why: string }> = {
    high: { label: 'High', color: 'success', why: 'At least 24 priced snapshots in the last 7 days and 5 or more units listed.' },
    medium: { label: 'Medium', color: 'default', why: 'At least 6 priced snapshots in the last 7 days.' },
    low: { label: 'Low', color: 'warning', why: 'Fewer than 6 priced snapshots in the last 7 days.' },
    none: { label: 'No price', color: 'default', why: 'Nothing was listed at the latest observation.' },
};

/** Evidence class of a price. It rates how much was observed, not how fresh it is. */
export const ConfidenceChip = ({ confidence }: { confidence: string }) => {
    const text = confidenceText[confidence] ?? confidenceText.none;
    return (
        <Tooltip title={text.why}>
            <Chip size='small' variant='outlined' color={text.color} label={`Confidence: ${text.label}`} />
        </Tooltip>
    );
};

/** Marks synthetic data wherever it is shown. */
export const FixtureChip = () => (
    <Tooltip title='Synthetic prices generated inside the application. Not a statement about any real market.'>
        <Chip size='small' color='warning' label='FIXTURE DATA' />
    </Tooltip>
);
