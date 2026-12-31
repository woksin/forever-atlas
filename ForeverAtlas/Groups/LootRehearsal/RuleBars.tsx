// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { RuleOutcome } from './lootRehearsal';
import { lootRehearsalText } from './lootRehearsalText';

interface Props {
    title: string;
    outcomes: RuleOutcome[];
    /** The value a full bar stands for. */
    full: number;
    /** Where the bar starts and ends. */
    bar: (outcome: RuleOutcome) => [from: number, to: number];
    value: (outcome: RuleOutcome) => string;
}

/** One question with a bar for each rule. The rules keep the same order everywhere, so the page does not rank them. */
export const RuleBars = ({ title, outcomes, full, bar, value }: Props) => {
    const text = useTranslation(lootRehearsalText);
    return (
        <section className='agenda-stack'>
            <h2 className='agenda-heading agenda-heading--sub'>{title}</h2>
            <dl className='loot-rehearsal__bars'>
                {outcomes.map(outcome => {
                    const [from, to] = bar(outcome);
                    return (
                        <div key={outcome.rule}>
                            <dt>{text.rules[outcome.rule]}</dt>
                            <dd>
                                <span className='loot-rehearsal__track' aria-hidden='true'>
                                    <span style={{ marginInlineStart: `${from / full * 100}%`, inlineSize: `${(to - from) / full * 100}%` }} />
                                </span>
                                <span>{value(outcome)}</span>
                            </dd>
                        </div>
                    );
                })}
            </dl>
        </section>
    );
};
