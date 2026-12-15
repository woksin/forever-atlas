// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { type RuleId, ruleFactSubjectKey } from './ruleCatalog.ts';

/** The part of a content timeline entry that decides a rule's status. */
export interface RuleFactCandidate {
    id: { toString(): string };
    /** ContentFactStatus: 1 confirmed, 2 rescheduled. */
    status: number;
    subjects: ReadonlyArray<{ key: string }>;
    verifiedAt?: Date | string | null;
}

export type RuleHelpStatus =
    | { verified: false }
    | { verified: true; factId: string; checkedAt: Date };

const confirmedStatuses = [1, 2];

/**
 * A rule is verified only by a confirmed (or rescheduled) fact on its subject key that records a verification time.
 * With several, the most recently verified wins. Anything else is unverified on this server.
 */
export const resolveRuleHelp = (rule: RuleId, facts: readonly RuleFactCandidate[] | undefined): RuleHelpStatus => {
    const key = ruleFactSubjectKey(rule);
    let best: { factId: string; checkedAt: Date } | undefined;
    for (const fact of facts ?? []) {
        if (!confirmedStatuses.includes(fact.status) || !fact.verifiedAt || !fact.subjects.some(subject => subject.key === key)) continue;
        const checkedAt = new Date(fact.verifiedAt);
        if (Number.isNaN(checkedAt.getTime())) continue;
        if (!best || checkedAt > best.checkedAt) best = { factId: fact.id.toString(), checkedAt };
    }
    return best ? { verified: true, ...best } : { verified: false };
};
