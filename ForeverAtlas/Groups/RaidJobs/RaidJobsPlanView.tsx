// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { HeadlineCard } from '../../Design/HeadlineCard';
import { fillTemplate } from '../../Localization/fillTemplate';
import { CopyMessage } from '../CopyMessage/CopyMessage';
import type { RaidJobPlan } from './RaidJobPlan';
import { raidJobsMessage } from './raidJobs';
import { raidJobsText } from './raidJobsText';

const headlineOf = (text: ReturnType<typeof raidJobsText.forLocale>, { missing, mostJobs }: RaidJobPlan): string => {
    if (missing === 1) return text.missingPlace;
    if (missing > 1) return fillTemplate(text.missingPlaces, { count: missing });
    return mostJobs === 1 ? text.atMostOne : fillTemplate(text.atMostMany, { count: mostJobs });
};

export const RaidJobsPlanView = ({ plan }: { plan: RaidJobPlan }) => {
    const text = useTranslation(raidJobsText);
    const missingLabel = (count: number) => count === 1 ? text.missingOne : fillTemplate(text.missingMany, { count });

    return <>
        <div role='status'>
            <HeadlineCard ariaLabel={text.plan} label={text.plan} value={headlineOf(text, plan)} basis={text.scope} />
        </div>
        <div className='raid-jobs__result'>
            <section className='agenda-stack agenda-stack--tight'>
                <h2 className='agenda-heading'>{text.byJob}</h2>
                <ul className='agenda-list agenda-wrap'>
                    {plan.jobs.map(({ name, players, missing }) => <li key={name}>
                        <strong>{name}:</strong> {players.length ? players.join(', ') : text.noPlayers}
                        {missing > 0 && <> — <strong>{missingLabel(missing)}</strong></>}
                    </li>)}
                </ul>
            </section>
            <section className='agenda-stack agenda-stack--tight'>
                <h2 className='agenda-heading'>{text.byPlayer}</h2>
                {plan.players.length ? <ul className='agenda-list agenda-wrap'>
                    {plan.players.map(({ name, jobs }) => <li key={name}>
                        <strong>{name}:</strong> {jobs.length ? jobs.join(', ') : text.noJobs}
                    </li>)}
                </ul> : <p className='agenda-text agenda-secondary'>{text.noPlayers}</p>}
            </section>
        </div>
        <CopyMessage title={text.message} copyLabel={text.copy} message={raidJobsMessage(plan, missingLabel)} />
    </>;
};
