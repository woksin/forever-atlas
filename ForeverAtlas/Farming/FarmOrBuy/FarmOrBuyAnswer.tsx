// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { formatCopper } from '../../Design/format';
import { HeadlineCard } from '../../Design/HeadlineCard';
import { fillTemplate } from '../../Localization/fillTemplate';
import { formatDuration } from '../money';
import type { FarmOrBuyPlan } from './FarmOrBuyPlan';
import { farmOrBuyText } from './farmOrBuyText';

export const FarmOrBuyAnswer = ({ plan }: { plan: FarmOrBuyPlan }) => {
    const text = useTranslation(farmOrBuyText);
    const locale = useLocale()?.formatLocale;
    const money = (copper: number) => Number.isFinite(copper) ? formatCopper(Math.round(copper), locale) : text.tooLarge;
    const time = (hours: number) => {
        const seconds = hours * 3600;
        if (!Number.isFinite(seconds)) return text.tooLarge;
        return seconds < 60 ? text.underMinute : formatDuration(seconds);
    };
    const { comparison } = plan;
    const farm = money(plan.farmCopperPerHour);
    return (
        <>
            <HeadlineCard ariaLabel={text.result} label={comparison ? text.result : text.worth}
                value={comparison ? text.verdict[comparison.verdict] : fillTemplate(text.perHour, { money: farm })}
                basis={comparison ? fillTemplate(text.basis, { farm, income: money(comparison.incomeCopperPerHour) }) : text.addIncome} />
            <div className='farm-or-buy__columns'>
                <section className='agenda-stack agenda-stack--tight'>
                    <h2 className='agenda-heading'>{text.farm}</h2>
                    <p className='agenda-text'>{fillTemplate(text.farmTime, { time: time(plan.farmHours) })}</p>
                    {comparison && <p className='agenda-text'>{fillTemplate(text.farmAlternative, { money: money(comparison.farmAlternativeCopper) })}</p>}
                </section>
                <section className='agenda-stack agenda-stack--tight'>
                    <h2 className='agenda-heading'>{text.buy}</h2>
                    <p className='agenda-text'>{fillTemplate(text.cost, { money: money(plan.buyCopper) })}</p>
                    {comparison && <p className='agenda-text'>{fillTemplate(text.buyTime, { time: time(comparison.buyHours) })}</p>}
                </section>
            </div>
            {comparison && <p className='agenda-text'>{fillTemplate(text.breakEven, { money: money(comparison.breakEvenCopper) })}</p>}
            {plan.luck && <div className='agenda-stack agenda-stack--tight'>
                {plan.luck.map(({ probability, tries, hours, capped }) => (
                    <p className='agenda-text' key={probability}>
                        {fillTemplate(capped ? text.firstDropCapped : text.firstDrop, {
                            chance: probability.toLocaleString(locale, { style: 'percent' }),
                            tries: tries === 1 ? text.oneTry : fillTemplate(text.tries, { count: tries.toLocaleString(locale) }),
                            time: time(hours),
                        })}
                    </p>
                ))}
            </div>}
        </>
    );
};
