// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { fillTemplate } from '../../Localization/fillTemplate';
import { CopyMessage } from '../CopyMessage/CopyMessage';
import { bestPlan, planForEveryone, type Plan, type TimedDungeon, type Want } from './tonightsDungeon';
import { tonightsDungeonText } from './tonightsDungeonText';

type Text = ReturnType<typeof tonightsDungeonText.forLocale>;

const duration = (text: Text, total: number): string => {
    const hours = Math.floor(total / 60);
    const minutes = total % 60;
    return fillTemplate(hours === 0 ? text.onlyMinutes : minutes === 0 ? text.onlyHours : text.hoursMinutes, { hours, minutes });
};

const wantLine = (text: Text, wants: readonly Want[]): string =>
    wants.map(want => want.reason ? fillTemplate(text.want, { player: want.player, reason: want.reason }) : want.player).join(', ');

const runNames = (text: Text, plan: Plan): string => plan.runs.map(run => run.name).join(text.then);

const planMessage = (text: Text, plan: Plan): string => [
    fillTemplate(text.messageTitle, { time: duration(text, plan.minutes) }),
    ...plan.runs.map((run, index) => `${index + 1}. ${run.name}: ${wantLine(text, run.wants)}`),
    ...(plan.leftOut.length > 0 ? [fillTemplate(text.messageLeftOut, { players: plan.leftOut.join(', ') })] : []),
].join('\n');

export const EveningPlan = ({ players, dungeons, available }: { players: readonly string[]; dungeons: readonly TimedDungeon[]; available: number }) => {
    const text = useTranslation(tonightsDungeonText);
    const plan = bestPlan(dungeons, players, available);
    if (!plan) return <p className='agenda-text'>{fillTemplate(text.nothingFits, { time: duration(text, Math.min(...dungeons.map(run => run.minutes))) })}</p>;
    const everyone = plan.leftOut.length > 0 ? planForEveryone(dungeons, players) : undefined;

    return <>
        <p className='agenda-text agenda-wrap tonights-dungeon__answer'>{runNames(text, plan)}</p>
        <p className='agenda-text'>{fillTemplate(plan.leftOut.length > 0 ? text.summary : text.everyone, {
            time: duration(text, plan.minutes), helped: plan.helped.length, players: players.length,
        })}</p>
        <ol className='tonights-dungeon__runs'>
            {plan.runs.map(run => <li key={run.name} className='agenda-wrap'><strong>{run.name}</strong> · {duration(text, run.minutes)}<br />{wantLine(text, run.wants)}</li>)}
        </ol>
        {plan.leftOut.length > 0 && <p className='agenda-text agenda-wrap'>{fillTemplate(text.leftOut, { players: plan.leftOut.join(', ') })}</p>}
        {everyone && <p className='agenda-text agenda-wrap'>{fillTemplate(text.more, { time: duration(text, everyone.minutes - available), runs: runNames(text, everyone) })}</p>}
        <CopyMessage title={text.message} message={planMessage(text, plan)} copyLabel={text.copy} />
    </>;
};
