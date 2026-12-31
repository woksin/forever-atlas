// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { CopyMessage } from '../../Groups/CopyMessage/CopyMessage';
import { fillTemplate } from '../../Localization/fillTemplate';
import type { Moment, Plan } from './beReady';
import { beReadyText } from './beReadyText';

type Text = ReturnType<typeof beReadyText.forLocale>;

const time = (text: Text, { clock, dayBefore }: Moment): string => dayBefore ? fillTemplate(text.dayBefore, { time: clock }) : clock;

const rows = (text: Text, plan: Plan): readonly (readonly [Moment, string])[] => [
    ...plan.steps.map(step => [step.at, fillTemplate(text.step, { name: step.name, minutes: step.minutes })] as const),
    ...(plan.spare ? [[plan.spare.at, fillTemplate(text.spareStep, { minutes: plan.spare.minutes })] as const] : []),
    [plan.start, text.startStep],
];

/** When to log in, then every step with its start time, then a copy of it all. */
export const CountdownPlan = ({ plan }: { plan: Plan }) => {
    const text = useTranslation(beReadyText);
    const answer = fillTemplate(text.logIn, { time: time(text, plan.logIn) });
    const message = [
        fillTemplate(text.messageTitle, { time: plan.start.clock }),
        ...[[plan.logIn, text.logInStep] as const, ...rows(text, plan)].map(([at, what]) => `${time(text, at)} ${what}`),
    ].join('\n');

    return <>
        <p className='agenda-text be-ready__answer'>{answer}</p>
        <ol className='be-ready__steps'>
            {rows(text, plan).map(([at, what], index) => <li key={index} className='agenda-wrap'><strong>{time(text, at)}</strong> · {what}</li>)}
        </ol>
        <CopyMessage title={text.message} message={message} copyLabel={text.copy} />
    </>;
};
