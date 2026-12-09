// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, IconButton, NumberInput, TextInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { DefinePriceBasket } from './Defining/Defining';
import { PriceBasketFormViewModel } from './PriceBasketFormViewModel';
import { PriceBasket } from './Listing/Listing';
import { MissingDataPolicy } from './MissingDataPolicy';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { forecastingText } from '../../forecastingText';
import { useForecastLabels } from '../../useForecastLabels';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ForecastSeries } from '../../Baselines/Viewing/Viewing';
import { formatInstant, parseUtcInput } from '../../../Content/labels';
import { formatRange } from '../../../Design/evidence';
import './PriceBasketForm.css';

const maxItems = 20;

interface Row { item: string; weight: string }

const UtcField = ({ label, value, onChange }: { label: string; value: string; onChange: (value: string) => void }) => {
    const id = useId();
    return <div className='price-basket-form__field'>
        <label htmlFor={id}>{label}</label>
        <input id={id} type='datetime-local' value={value} onChange={event => onChange(event.target.value)} />
    </div>;
};

const WeightField = ({ label, value, onChange }: { label: string; value: string; onChange: (value: string) => void }) => {
    const id = useId();
    const parsed = Number(value);
    return <div className='price-basket-form__field'>
        <label htmlFor={id}>{label}</label>
        <NumberInput id={id} value={value.trim() === '' || Number.isNaN(parsed) ? null : parsed} useGrouping={false} maximumFractionDigits={20}
            onChange={next => onChange(next === null ? '' : String(next))} />
    </div>;
};

const toInput = (date: Date) => new Date(date).toISOString().slice(0, 16);

interface PriceBasketFormProps {
    /** Series the basket items are chosen from; one entry per item. */
    series: ForecastSeries[];
    /** When set, saving publishes a new version of this basket instead of a new basket. */
    basket?: PriceBasket;
    onSaved: () => void;
}

/** Define a basket, or publish a new version of one. Published versions are never edited. */
export const PriceBasketForm = withViewModel<PriceBasketFormViewModel, PriceBasketFormProps>(PriceBasketFormViewModel, ({ viewModel, props: { series, basket, onSaved } }) => {
    const { basket: text } = useTranslation(forecastingText);
    const format = useMessageFormat();
    const nameId = useId();
    const { policyExplanations, policyLabels } = useForecastLabels();
    const latest = basket ? [...basket.versions].sort((a, b) => b.version - a.version)[0] : undefined;
    const [command] = DefinePriceBasket.use();
    const [name, setName] = useState(basket?.name ?? '');
    const [rows, setRows] = useState<Row[]>(latest ? [...latest.items].map(i => ({ item: i.item as unknown as string, weight: String(i.weight) })) : [{ item: '', weight: '1' }]);
    const [start, setStart] = useState(latest ? toInput(latest.basePeriodStart) : toInput(new Date(Date.now() - 14 * 86400_000)));
    const [end, setEnd] = useState(latest ? toInput(latest.basePeriodEnd) : toInput(new Date(Date.now() - 7 * 86400_000)));
    const [policy, setPolicy] = useState<MissingDataPolicy>(latest?.policy ?? MissingDataPolicy.excludeAndRenormalise);
    const items = [...new Map(series.map(s => [s.item as unknown as string, s])).values()];

    const update = (index: number, change: Partial<Row>) => setRows(rows.map((row, i) => (i === index ? { ...row, ...change } : row)));
    const weights = rows.map(r => Number(r.weight));
    const valid = name.trim() !== '' && rows.length > 0 && rows.every((r, i) => r.item !== '' && Number.isFinite(weights[i]) && weights[i] > 0)
        && new Set(rows.map(r => r.item)).size === rows.length && !!parseUtcInput(start) && !!parseUtcInput(end);

    const submit = async (event: FormEvent) => {
        event.preventDefault();
        const from = parseUtcInput(start);
        const to = parseUtcInput(end);
        if (!valid || !from || !to) return;
        command.basketId = basket ? basket.id : Guid.parse(crypto.randomUUID());
        command.name = name.trim();
        command.items = rows.map((r, i) => ({ item: r.item, weight: weights[i] })) as never;
        command.basePeriodStart = from;
        command.basePeriodEnd = to;
        command.policy = policy;
        if (await viewModel.save(command, text.saveFailed)) onSaved();
    };

    return (
        <form className='price-basket-form' onSubmit={submit}>
            <h3 className='price-basket-form__title'>{basket ? format.fill(text.newVersion, { name: basket.name, latest: basket.latestVersion }) : text.define}</h3>
            <div className='price-basket-form__field'>
                <label htmlFor={nameId}>{text.name}</label>
                <TextInput id={nameId} value={name} onChange={setName} maxLength={80} />
            </div>
            {rows.map((row, index) => (
                <div key={index} className='price-basket-form__row'>
                    <LabeledDropdown label={format.fill(text.item, { index: index + 1 })} value={row.item} onChange={next => update(index, { item: next })} className='price-basket-form__item' width='260px'
                        options={items.map(s => ({ value: s.item as unknown as string, label: s.itemName }))} />
                    <WeightField label={text.weight} value={row.weight} onChange={weight => update(index, { weight })} />
                    <IconButton type='button' variant='ghost' icon='×' aria-label={format.fill(text.removeItem, { index: index + 1 })} disabled={rows.length === 1} onClick={() => setRows(rows.filter((_, i) => i !== index))} />
                </div>
            ))}
            <div><Button type='button' variant='ghost' size='small' disabled={rows.length >= maxItems} onClick={() => setRows([...rows, { item: '', weight: '1' }])}>{text.addItem}</Button></div>
            <div className='price-basket-form__dates'>
                <UtcField label={text.baseStart} value={start} onChange={setStart} />
                <UtcField label={text.baseEnd} value={end} onChange={setEnd} />
            </div>
            <LabeledDropdown label={text.policy} value={String(policy)} onChange={next => setPolicy(Number(next) as MissingDataPolicy)} help={policyExplanations[policy]} width='140px'
                options={(Object.values(MissingDataPolicy).filter(v => typeof v === 'number') as MissingDataPolicy[]).map(value => ({ value: String(value), label: policyLabels[value] }))} />
            <span className='price-basket-form__note'>
                {format.fill(text.note, { range: formatRange(formatInstant(parseUtcInput(start)), formatInstant(parseUtcInput(end)), format.locale), max: maxItems })}
            </span>
            {viewModel.error && <Message severity='error' text={viewModel.error} />}
            <div><Button type='submit' disabled={viewModel.busy || !valid}>{viewModel.busy ? text.saving : basket ? text.publishVersion : text.publishBasket}</Button></div>
        </form>
    );
});
