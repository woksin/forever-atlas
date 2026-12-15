// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** Game rules the app's own figures rely on. */
export const ruleIds = ['instance-entry-cap', 'mail-return-time', 'cooldown-types', 'auction-duration-deposit', 'resets'] as const;

export type RuleId = typeof ruleIds[number];

/**
 * The content-fact subject key that confirms a rule. A confirmed content fact on this ContentKey subject is the
 * verified-facts entry for the rule. No fixture fact uses these keys, so every card starts as unverified.
 */
export const ruleFactSubjectKey = (rule: RuleId): string => `rule:${rule}`;
