// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { designText } from './designText';

/**
 * The evidence vocabulary (B-391, ADR 0190): one age formatter (`formatRelative` in format.ts), one range formatter
 * (`formatRange`) and one staleness table (`stalenessLimits`). The server mirror is Staleness/StalenessLimits.cs;
 * change both together. Terms link to the glossary (observed, inferred, range, estimate, fresh, stale, unknown).
 */

const hour = 3600 * 1000;
const day = 24 * hour;

/** Which kind of evidence an age is judged against. */
export type EvidenceSource = 'characterSection' | 'recordedTimer' | 'mailbox' | 'marketFresh' | 'marketStale' | 'unsavedLockout';

/**
 * Milliseconds after which an observation of this source is stale (or, for `marketFresh`, no longer fresh).
 * Limits that differ on purpose carry their reason in docs/architecture/evidence-vocabulary.md and in the server table.
 */
export const stalenessLimits: Record<EvidenceSource, number> = {
    characterSection: 7 * day,
    recordedTimer: 7 * day,
    mailbox: 3 * day,
    marketFresh: 4 * hour,
    marketStale: 24 * hour,
    unsavedLockout: 24 * hour,
};

/** True when the observation is older than the limit for its source (character sections by default). */
export const isOlderThanLimit = (observedAt: Date | string, now: Date = new Date(), source: EvidenceSource = 'characterSection'): boolean =>
    now.getTime() - new Date(observedAt).getTime() > stalenessLimits[source];

/**
 * A range as one label: `low–high` for compact values, `low to high` when either end contains an ordinary space (such as a price).
 * Equal ends read as the one value, and a missing end is never invented: the caller shows its own unknown text.
 */
export const formatRange = (low: string, high: string, locale = 'en'): string => {
    if (low === high) return low;
    if (low.includes(' ') || high.includes(' ')) return `${low} ${designText.forLocale(locale).evidence.rangeTo} ${high}`;
    return `${low}–${high}`;
};
