// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Chip, Tooltip } from '@mui/material';
import { StateShape, useStateIcon } from '../Design/StateIcon';
import { WithGlossary } from '../Glossary/GlossaryHint';
import { GlossaryTermKey } from '../Glossary/glossaryTerms';
import { Freshness } from './Freshness';
import { evidenceAgeMarkers } from '../Design/evidence';
import { useEvidenceAgeLimits } from '../Design/EvidenceAgeContext';
import { marketEvidenceAge } from './marketFormat';
import { useMarketFormat } from './useMarketFormat';

const freshnessColor: Record<Freshness, 'success' | 'warning' | 'error' | 'default'> = {
    [Freshness.Fresh]: 'success',
    [Freshness.Aging]: 'warning',
    [Freshness.Stale]: 'error',
    [Freshness.Unknown]: 'default',
};

const freshnessShape: Record<Freshness, StateShape> = {
    [Freshness.Fresh]: 'good',
    [Freshness.Aging]: 'attention',
    [Freshness.Stale]: 'bad',
    [Freshness.Unknown]: 'neutral',
};

const confidenceShape: Record<string, StateShape> = { high: 'good', medium: 'partial', low: 'attention', none: 'neutral' };

const inferredFactType = 'inferred';

const freshnessTerm: Record<Freshness, GlossaryTermKey> = {
    [Freshness.Fresh]: 'fresh',
    [Freshness.Aging]: 'fresh',
    [Freshness.Stale]: 'stale',
    [Freshness.Unknown]: 'unknown',
};

/**
 * Age of an observation with its state in words, so the state never depends on colour alone.
 * An inferred time is the latest the value can have been observed, so it is never shown as fresh.
 */
export const FreshnessChip = ({ observedAt, factType }: { observedAt: Date | string | undefined; factType?: string }) => {
    const { text, format, dateTime, relative } = useMarketFormat();
    const freshnessLabel: Record<Freshness, string> = {
        [Freshness.Fresh]: text.freshness.fresh,
        [Freshness.Aging]: text.freshness.aging,
        [Freshness.Stale]: text.freshness.stale,
        [Freshness.Unknown]: text.freshness.unknown,
    };
    const isUpperBound = factType === inferredFactType;
    const { freshness: byAge, assessment } = marketEvidenceAge(observedAt, undefined, useEvidenceAgeLimits());
    const freshness = isUpperBound && byAge === Freshness.Fresh ? Freshness.Aging : byAge;
    const icon = useStateIcon(freshnessShape[freshness]);
    const label = observedAt ? format.fill(text.freshness.label, { state: freshnessLabel[freshness], age: relative(observedAt) }) : text.freshness.neverObserved;
    return (
        <WithGlossary term={isUpperBound ? 'inferred' : freshnessTerm[freshness]}>
        <Tooltip title={format.fill(isUpperBound ? text.freshness.observedNoLaterThan : text.freshness.observed, { time: dateTime(observedAt) })}>
            <Chip
                size='small'
                icon={icon}
                variant={freshness === Freshness.Unknown ? 'outlined' : 'filled'}
                color={freshnessColor[freshness]}
                label={[label, ...evidenceAgeMarkers(assessment, format.locale)].join(' · ')}
            />
        </Tooltip>
        </WithGlossary>
    );
};

const confidenceColor: Record<string, 'success' | 'warning' | 'default'> = { high: 'success', medium: 'default', low: 'warning', none: 'default' };

/** Evidence class of a price. It rates how much was observed, not how fresh it is. */
export const ConfidenceChip = ({ confidence }: { confidence: string }) => {
    const { text, format } = useMarketFormat();
    const key = (confidence in confidenceColor ? confidence : 'none') as 'high' | 'medium' | 'low' | 'none';
    const icon = useStateIcon(confidenceShape[key]);
    return (
        <WithGlossary term='confidence'>
            <Tooltip title={text.confidence[`${key}Why` as const]}>
                <Chip size='small' icon={icon} variant='outlined' color={confidenceColor[key]} label={format.fill(text.confidence.label, { level: text.confidence[key] })} />
            </Tooltip>
        </WithGlossary>
    );
};

/** Marks synthetic data wherever it is shown. */
export const FixtureChip = () => {
    const { text } = useMarketFormat();
    const icon = useStateIcon('attention');
    return (
        <WithGlossary term='fixture'>
            <Tooltip title={text.fixture.chipHint}>
                <Chip size='small' icon={icon} color='warning' label={text.fixture.chip} />
            </Tooltip>
        </WithGlossary>
    );
};
