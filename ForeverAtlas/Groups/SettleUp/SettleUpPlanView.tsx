// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { formatCopper } from '../../Design/format';
import { HeadlineCard } from '../../Design/HeadlineCard';
import { NativeCardTable } from '../../Design/NativeCardTable';
import { fillTemplate } from '../../Localization/fillTemplate';
import { CopyMessage } from '../CopyMessage/CopyMessage';
import type { SettleUpPlan } from './SettleUpPlan';
import { settleUpMessage } from './settleUpMessage';
import { settleUpText } from './settleUpText';

export const SettleUpPlanView = ({ plan }: { plan: SettleUpPlan }) => {
    const text = useTranslation(settleUpText);
    const locale = useLocale()?.formatLocale;
    const breakdownId = useId();
    const amount = (copper: number) => formatCopper(copper, locale);
    const paymentCount = plan.payments.length;
    const headline = paymentCount === 0 ? text.noPayments : paymentCount === 1 ? text.onePayment :
        fillTemplate(text.manyPayments, { count: paymentCount });
    const payerCount = plan.players.filter(({ paid }) => paid > 0).length;
    const basis = fillTemplate(payerCount === 1 ? text.onePayer : text.manyPayers, { total: amount(plan.totalPaid), count: payerCount });
    const payments = plan.payments.map(({ from, to, copper }) => fillTemplate(text.transfer, { from, to, amount: amount(copper) }));
    const extra = plan.players.filter(player => player.extra > 0).map(({ name, extra }) =>
        fillTemplate(text.extraPlayer, { name, amount: amount(extra) }));

    return <>
        <div role='status'>
            <HeadlineCard ariaLabel={text.plan} label={text.plan} value={headline} basis={basis} />
        </div>
        {payments.length > 0 && <section className='agenda-stack agenda-stack--tight'>
            <h2 className='agenda-heading'>{text.transfers}</h2>
            <ul className='agenda-list agenda-wrap'>
                {payments.map((payment, index) => <li key={plan.payments[index].from + ':' + plan.payments[index].to}>{payment}</li>)}
            </ul>
        </section>}
        <section className='agenda-stack agenda-stack--tight'>
            <h2 id={breakdownId} className='agenda-heading'>{text.breakdown}</h2>
            <NativeCardTable layout='brief' aria-labelledby={breakdownId} className='settle-up__table'>
                <thead>
                    <tr>
                        <th scope='col'>{text.player}</th>
                        <th scope='col'>{text.paid}</th>
                        <th scope='col'>{text.share}</th>
                        <th scope='col'>{text.difference}</th>
                    </tr>
                </thead>
                <tbody>
                    {plan.players.map(({ name, paid, share, balance }) => <tr key={name}>
                        <th scope='row'>{name}</th>
                        <td>{amount(paid)}</td>
                        <td>{amount(share)}</td>
                        <td>{balance === 0 ? text.even : fillTemplate(balance > 0 ? text.getsBack : text.owes, { amount: amount(Math.abs(balance)) })}</td>
                    </tr>)}
                </tbody>
            </NativeCardTable>
            {extra.length > 0 && <p className='agenda-text agenda-secondary agenda-wrap'>{fillTemplate(text.extra, { players: extra.join(', ') })}</p>}
        </section>
        <CopyMessage title={text.message} copyLabel={text.copyMessage} message={settleUpMessage(payments, text.noPayments)} />
    </>;
};
