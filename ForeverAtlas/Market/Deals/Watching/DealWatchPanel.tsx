// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Checkbox, Surface } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { formatCopper } from '../../../Design/format';
import { FoldedSection } from '../../../Design/FoldedSection';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { BuyRulesEditor } from '../BuyRules/BuyRulesEditor';
import { BuyRulesForWorkspace } from '../BuyRules/BuyRuleSettings';
import { dealLabel } from '../dealText';
import { DealWatchInMarket, type DealWatchSignal } from './Watching';
import { dealWatchText } from './dealWatchText';
import '../deals.css';

const purposeLinks: Record<string, string> = { goal: '/goals', restock: '/inventory?tab=restock', craft: '/workshop' };

const Signal = ({ signal, checked, onCheck }: { signal: DealWatchSignal; checked: boolean; onCheck: (checked: boolean) => void }) => {
    const text = useTranslation(dealWatchText);
    const format = useMessageFormat();
    const item = signal.itemName ?? format.fill(text.itemName, { itemId: signal.itemId });
    const money = (amount: number) => `${amount < 0 ? '−' : ''}${formatCopper(Math.abs(amount), format.locale)}`;
    const scanDay = !signal.inferredTime && signal.source === 'auctionator-scan';
    const scanLabel = signal.inferredTime ? text.inferred : scanDay ? text.scanDay : text.scan;
    const resale = signal.resale;
    const purpose = signal.rule.purpose;
    const link = purpose == null ? undefined : purposeLinks[purpose];

    return <li><Surface className='deals-card'>
        <div className='deals-section deals-section--tight'>
            <div className='deals-row'>
                <Checkbox label={item} checked={checked} aria-label={format.fill(text.checked, { item })} onChange={onCheck} />
                {signal.isStale && <Tag severity='warn' value={text.stale} />}
                {signal.isFixture && <Tag severity='secondary' value={text.fixture} />}
            </div>
            <p className='deals-text'>{format.fill(text.prices, {
                ask: money(signal.askCopper), ceiling: money(signal.ceilingCopper), gap: money(signal.ceilingCopper - signal.askCopper),
            })}</p>
            {signal.referenceCopper != null && <p className='deals-text'>{format.fill(text.reference, {
                basis: dealLabel(text.bases, signal.rule.priceBasis), price: money(signal.referenceCopper),
            })}</p>}
            <p className='deals-text'>{format.fill(signal.stackQuantity == null ? text.unknownQuantity : text.quantity, {
                quantity: format.number(signal.stackQuantity ?? 0), minimum: format.number(signal.rule.minimumQuantity),
            })} · {text.unknownAge}</p>
            <p className='deals-text deals-muted'>{format.fill(scanLabel, {
                source: dealLabel(text.sources, signal.source), time: format.instant(signal.scanTime),
                day: new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium', timeZone: 'UTC' }).format(new Date(signal.scanTime)),
            })}</p>
            {resale && <p className='deals-text deals-muted'>{format.fill(
                resale.depositCopper == null ? text.resaleWithoutDeposit : text.resale,
                { margin: money(resale.marginCopper), cut: format.number(resale.cutBasisPoints / 100, 2), deposit: money(resale.depositCopper ?? 0),
                    price: money(resale.referenceCopper), basis: dealLabel(text.bases, resale.referenceBasis) },
            )}</p>}
            {purpose && link && <Link to={link}>{dealLabel(text.purposes, purpose)}</Link>}
        </div>
    </Surface></li>;
};

export const DealWatchPanel = ({ workspaceId, marketKey }: { workspaceId: Guid; marketKey: string }) => {
    const text = useTranslation(dealWatchText);
    const format = useMessageFormat();
    const [settings] = BuyRulesForWorkspace.use({ workspaceId });
    const [result] = DealWatchInMarket.use({ workspaceId, marketKey });
    const [checked, setChecked] = useState<string[]>([]);
    const [choice, setChoice] = useState<boolean>();
    const rules = settings.data?.[0]?.rules ?? [];
    const view = result.isReady && result.hasData ? result.data : undefined;
    const mark = (key: string, value: boolean) => setChecked(previous => value ? [...previous, key].slice(-100) : previous.filter(id => id !== key));

    return <div className='deals-section'>
        <FoldedSection title={`${text.title} (${format.number((view?.signals.length ?? 0) + (view?.hiddenSignals ?? 0))})`}
            titleId='deal-alerts' level='h2' choice={choice} onChoose={setChoice}>
            <div role='alert'><Message severity='info' text={text.help} live={false} /></div>
            <QueryState {...result} hasData={result.hasData} isEmpty={result.hasData && !view?.signals.length}
                emptyMessage={rules.length === 0 ? text.noRules : text.noSignals}>
                {!!view?.signals.length && <>
                    <p className='deals-text deals-muted'>{format.fill(text.expiry, { hours: view.maxScanAgeHours })}</p>
                    <ul className='deals-list'>
                        {view.signals.map(signal => <Signal key={signal.key} signal={signal} checked={checked.includes(signal.key)}
                            onCheck={value => mark(signal.key, value)} />)}
                    </ul>
                    {view.hiddenSignals > 0 && <p className='deals-text'>{format.fill(text.more, { count: view.hiddenSignals })}</p>}
                </>}
            </QueryState>
        </FoldedSection>
        <QueryState {...settings} hasData={settings.hasData}>
            {settings.isSuccess && <BuyRulesEditor workspaceId={workspaceId} rules={rules} />}
        </QueryState>
    </div>;
};
