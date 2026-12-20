// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Checkbox, NumberInput } from '@cratis/components/Common';
import type { LiquidationContributor } from '../../Inventory/Valuation/Liquidation/Liquidation';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { activityYieldText } from '../../Today/ActivityYield/activityYieldText';
import type { SandboxBaseline } from './SandboxBaseline';
import type { Scenario } from './Scenario';
import { maxPurchaseGold, maxSaleItems, readScenario, storeScenario } from './scenarioStorage';
import { validMix } from './simulate';
import { whatIfText } from './whatIfText';

export const useScenario = (key: string) => {
    const [value, setValue] = useState(() => readScenario(key));
    const [failed, setFailed] = useState(false);
    const update = (next: Scenario) => {
        setValue(next);
        setFailed(!storeScenario(key, next));
    };
    return { value, update, failed };
};

const Knob = ({ label, value, max, digits, update }: {
    label: string; value?: number; max: number; digits: number; update: (value?: number) => void;
}) => {
    const id = useId();
    const { locale } = useMessageFormat();
    return <div className='goals-column'>
        <label htmlFor={id}>{label}</label>
        <NumberInput id={id} formatLocale={locale} value={value ?? null} min={0} max={max} maximumFractionDigits={digits}
            onChange={input => {
                if (input == null) update();
                else if (Number.isFinite(input) && input >= 0 && input <= max) update(input);
            }} />
    </div>;
};

const MixControls = ({ activities, state }: { activities: SandboxBaseline['activities']; state: ReturnType<typeof useScenario> }) => {
    const text = useTranslation(whatIfText);
    const labels = useTranslation(activityYieldText);
    const format = useMessageFormat();
    const { mix } = state.value;
    const activityLabels = [labels.farming.label, labels.cooldownCrafts.label, labels.auctionTrading.label, labels.raidCash.label];
    return <div className='goals-column'>
        <Checkbox label={text.useMix} checked={!!mix} onChange={enabled => state.update({ ...state.value, mix: enabled ? [100, 0, 0, 0] : undefined })} />
        {mix && <>
            <p className='goals-body goals-secondary'>{text.mixHint}</p>
            {activityLabels.map((activity, index) => {
                const rate = activities.find(row => row.activity === index);
                const label = rate?.lowCopperPerHour != null && rate.highCopperPerHour != null ? text.activityPercent : text.activityUnknown;
                return <Knob key={index} label={format.fill(label, { activity })} value={mix[index]} max={100} digits={0}
                    update={value => state.update({ ...state.value, mix: mix.map((part, position) => position === index ? Math.round(value ?? 0) : part) })} />;
            })}
            {!validMix(mix) && <p className='goals-body' role='status'>{text.invalidMix}</p>}
        </>}
    </div>;
};

export const useGoldRange = () => {
    const text = useTranslation(whatIfText);
    const format = useMessageFormat();
    const gold = new Intl.NumberFormat(format.locale, { maximumFractionDigits: 2 });
    return (low: number, high: number) => format.fill(text.gold, {
        low: gold.format(Math.floor(low / 100) / 100), high: gold.format(Math.ceil(high / 100) / 100),
    });
};

const SaleControls = ({ contributors, loading, state }: {
    contributors: readonly LiquidationContributor[]; loading: boolean; state: ReturnType<typeof useScenario>;
}) => {
    const text = useTranslation(whatIfText);
    const format = useMessageFormat();
    const gold = useGoldRange();
    const selected = state.value.saleIds ?? [];
    const unavailable = selected.filter(id => !contributors.some(row => row.itemId === id));
    const toggle = (id: number, checked: boolean) => state.update({ ...state.value, saleIds: checked ? [...selected, id] : selected.filter(value => value !== id) });
    return <details>
        <summary>{text.sale}</summary>
        <p className='goals-body goals-secondary'>{text.saleHint}</p>
        {loading ? <p className='goals-body' role='status'>{text.loadingItems}</p> : <div className='goals-column'>
            {!contributors.length && <p className='goals-body'>{text.noItems}</p>}
            {contributors.map(row => <Checkbox key={row.itemId} label={format.fill(text.itemSale, {
                item: row.itemName ?? format.fill(text.item, { id: row.itemId }),
                quantity: row.quantity, range: gold(row.lowCopper, row.highCopper),
            })} checked={selected.includes(row.itemId)} disabled={selected.length >= maxSaleItems && !selected.includes(row.itemId)}
                onChange={checked => toggle(row.itemId, checked)} />)}
            {unavailable.map(id => <Checkbox key={id} label={format.fill(text.itemUnavailable, { id })} checked
                onChange={() => toggle(id, false)} />)}
        </div>}
    </details>;
};

export const ScenarioControls = ({ title, baseline, state, contributors, loadingItems }: {
    title: string; baseline: SandboxBaseline; state: ReturnType<typeof useScenario>;
    contributors: readonly LiquidationContributor[]; loadingItems: boolean;
}) => {
    const text = useTranslation(whatIfText);
    const { value, update, failed } = state;
    return <fieldset className='what-if-controls goals-column goals-column--gap-2'>
        <legend>{title}</legend>
        <Knob label={text.hours} value={value.hours ?? baseline.observedHoursPerWeek} max={168} digits={2} update={hours => update({ ...value, hours })} />
        <MixControls activities={baseline.activities} state={state} />
        <SaleControls contributors={contributors} loading={loadingItems} state={state} />
        <Knob label={text.purchase} value={value.purchaseGold ?? 0} max={maxPurchaseGold} digits={4} update={purchaseGold => update({ ...value, purchaseGold })} />
        <Button type='button' onClick={() => update({})}>{text.reset}</Button>
        {failed && <p className='goals-body' role='status'>{text.unsaved}</p>}
    </fieldset>;
};
