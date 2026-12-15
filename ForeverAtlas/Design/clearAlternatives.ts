// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** The minimum gain over the headline for an alternative to be shown, as a fraction of the headline value. */
export const minimumAlternativeGain = 0.1;

/** The threshold as the percentage the sentence states, so the sentence and the rule never disagree. */
export const minimumAlternativeGainPercent = `${Math.round(minimumAlternativeGain * 100)}%`;

interface Candidate {
    /** The comparable value, in the same unit as the headline; absent when it is not known. */
    value?: number | null;
    /** False only when the data says the alternative cannot be done at the held quantity; absent means nothing is known against it. */
    feasible?: boolean;
}

/**
 * Keeps the alternatives that clearly win: a known value at least the minimum gain above the headline's, not known to be
 * infeasible at the held quantity. With no known headline value no gain can be stated, so nothing is kept, and a candidate
 * without a value is never given an invented gain.
 */
export const clearAlternatives = <T extends Candidate>(headlineValue: number | null | undefined, candidates: readonly T[], minimumGain = minimumAlternativeGain): T[] => {
    if (headlineValue == null) {
        return [];
    }
    const required = Math.abs(headlineValue) * minimumGain;
    return candidates.filter(candidate => candidate.feasible !== false
        && candidate.value != null
        && candidate.value > headlineValue
        && candidate.value - headlineValue >= required);
};
