// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { HeadlineCard } from '../../Design/HeadlineCard';
import { fillTemplate } from '../../Localization/fillTemplate';
import { CopyMessage } from '../CopyMessage/CopyMessage';
import type { FairBenchPlan } from './FairBenchPlan';
import { fairBenchMessage } from './fairBench';
import { fairBenchText } from './fairBenchText';

export const FairBenchPlanView = ({ plan }: { plan: FairBenchPlan }) => {
    const text = useTranslation(fairBenchText);
    const headline = plan.bench.length === 0 ? text.noBench : plan.bench.length === 1 ? text.oneBenched :
        fillTemplate(text.manyBenched, { count: plan.bench.length });

    return <>
        <div role='status'>
            <HeadlineCard ariaLabel={text.plan} label={text.plan} value={headline} basis={text.scope} />
        </div>
        <div className='fair-bench__result'>
            {plan.bench.length > 0 && <section className='agenda-stack agenda-stack--tight'>
                <h2 className='agenda-heading'>{text.bench}</h2>
                <ul className='agenda-list agenda-wrap'>
                    {plan.bench.map(({ name, timesSatOut }) => <li key={name}>
                        <strong>{name}:</strong> {fillTemplate(timesSatOut === 1 ? text.satOnce : text.satMany, { count: timesSatOut })}
                    </li>)}
                </ul>
            </section>}
            {(plan.keptForRole.length > 0 || plan.missing.length > 0) && <div className='agenda-stack'>
                {plan.keptForRole.length > 0 && <section className='agenda-stack agenda-stack--tight'>
                    <h2 className='agenda-heading'>{text.kept}</h2>
                    <ul className='agenda-list agenda-wrap'>
                        {plan.keptForRole.map(({ name, role }) => <li key={name}>
                            {fillTemplate(role === 'tank' ? text.keptTank : text.keptHealer, { name })}
                        </li>)}
                    </ul>
                </section>}
                {plan.missing.length > 0 && <section className='agenda-stack agenda-stack--tight'>
                    <h2 className='agenda-heading'>{text.shortage}</h2>
                    <ul className='agenda-list agenda-wrap'>
                        {plan.missing.map(({ role, count }) => <li key={role}>
                            {fillTemplate(role === 'tank' ? (count === 1 ? text.missingTank : text.missingTanks) :
                                (count === 1 ? text.missingHealer : text.missingHealers), { count })}
                        </li>)}
                    </ul>
                </section>}
            </div>}
        </div>
        <CopyMessage title={text.message} copyLabel={text.copyMessage} message={fairBenchMessage(plan, text.bench, text.noBench)} />
        <CopyMessage title={text.nextList} copyLabel={text.copyList} message={plan.nextList} />
    </>;
};
