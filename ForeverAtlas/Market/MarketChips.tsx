// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Tooltip } from '@cratis/components/Common';
import { Tag, type TagSeverity } from '@cratis/components/Display';
import { StateShape, useStateIcon } from '../Design/StateIcon';
import { WithGlossary } from '../Glossary/GlossaryHint';
import { GlossaryTermKey } from '../Glossary/glossaryTerms';
import { Freshness } from './Freshness';
import { evidenceAgeMarkers } from '../Design/evidence';
import { useEvidenceAgeLimits } from '../Design/EvidenceAgeContext';
import { marketEvidenceAge } from './marketFormat';
import { useMarketFormat } from './useMarketFormat';

const freshnessSeverity: Record<Freshness, TagSeverity> = {
    [Freshness.Fresh]: 'success',
    [Freshness.Aging]: 'warn',
    [Freshness.Stale]: 'danger',
    [Freshness.Unknown]: 'secondary',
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
 * Compact puts the age-limit note on a line below the chip, for narrow table columns.
 */
export const FreshnessChip = ({ observedAt, factType, compact = false }: { observedAt: Date | string | undefined; factType?: string; compact?: boolean }) => {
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
    const markers = evidenceAgeMarkers(assessment, format.locale);
    const chip = (
        <WithGlossary term={isUpperBound ? 'inferred' : freshnessTerm[freshness]}>
            <Tooltip content={format.fill(isUpperBound ? text.freshness.observedNoLaterThan : text.freshness.observed, { time: dateTime(observedAt) })}>
                <span>
                    <Tag icon={icon} severity={freshnessSeverity[freshness]} value={(compact ? [label] : [label, ...markers]).join(' · ')} />
                </span>
            </Tooltip>
        </WithGlossary>
    );
    return compact && markers.length > 0 ? <>{chip}<div className='prices-muted-caption'>{markers.join(' · ')}</div></> : chip;
};

const confidenceSeverity: Record<string, TagSeverity> = { high: 'success', medium: 'secondary', low: 'warn', none: 'secondary' };

/** Evidence class of a price. It rates how much was observed, not how fresh it is. Compact shows only the level, under a heading that names it. */
export const ConfidenceChip = ({ confidence, compact = false }: { confidence: string; compact?: boolean }) => {
    const { text, format } = useMarketFormat();
    const key = (confidence in confidenceSeverity ? confidence : 'none') as 'high' | 'medium' | 'low' | 'none';
    const icon = useStateIcon(confidenceShape[key]);
    return (
        <WithGlossary term='confidence'>
            <Tooltip content={text.confidence[`${key}Why` as const]}>
                <span>
                    <Tag icon={icon} severity={confidenceSeverity[key]} value={compact ? text.confidence[key] : format.fill(text.confidence.label, { level: text.confidence[key] })} />
                </span>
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
            <Tooltip content={text.fixture.chipHint}>
                <span>
                    <Tag icon={icon} severity='warn' value={text.fixture.chip} />
                </span>
            </Tooltip>
        </WithGlossary>
    );
};
