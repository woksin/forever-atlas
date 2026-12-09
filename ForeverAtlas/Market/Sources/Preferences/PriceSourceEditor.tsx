// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { Button, NumberInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { QueryState } from '../../../Design/QueryState';
import { PriceSourceEditorViewModel, type DraftRule } from './PriceSourceEditorViewModel';
import { useSourcesLabels } from '../useSourcesLabels';
import '../SourcesViews.css';
import { PriceSourceOption, PriceSourceOptions, PriceSourcePreferenceForWorkspace, PriceSourceRule, SetPriceSourcePreference } from './Preferences';

const defaultAgeHours = 24;

const validAge = (hours: number | null): hours is number => hours !== null && Number.isInteger(hours) && hours >= 1 && hours <= 8760;

interface PreferenceRowProps {
    rule: DraftRule;
    option?: PriceSourceOption;
    busy: boolean;
    first: boolean;
    last: boolean;
    onMove: (direction: -1 | 1) => void;
    onChange: (hours: number | null) => void;
    onRemove: () => void;
}

const PreferenceRow = ({ rule, option, busy, first, last, onMove, onChange, onRemove }: PreferenceRowProps) => {
    const { text: sources, format } = useSourcesLabels();
    const text = sources.preference;
    const name = option?.name ?? rule.providerId;
    const ageId = useId();
    return <li className='sources-preference__item'>
        <div className='sources-row sources-preference__row'>
            <span className='sources-preference__name'>{name}{option?.isFixture ? text.synthetic : ''}</span>
            <div className='sources-preference__age'>
                <label htmlFor={ageId}>{format.fill(text.maxAge, { name })}</label>
                <NumberInput id={ageId} value={rule.hours} disabled={busy} maximumFractionDigits={20}
                    invalid={!validAge(rule.hours)} onChange={onChange} />
            </div>
            <Button variant='ghost' aria-label={format.fill(text.moveUpLabel, { name })} disabled={busy || first} onClick={() => onMove(-1)}>{text.up}</Button>
            <Button variant='ghost' aria-label={format.fill(text.moveDownLabel, { name })} disabled={busy || last} onClick={() => onMove(1)}>{text.down}</Button>
            <Button variant='ghost' aria-label={format.fill(text.removeLabel, { name })} disabled={busy} onClick={onRemove}>{text.remove}</Button>
        </div>
    </li>;
};

interface FormProps { workspaceId: Guid; options: PriceSourceOption[]; saved?: PriceSourceRule[] }

const PreferenceForm = withViewModel<PriceSourceEditorViewModel, FormProps>(PriceSourceEditorViewModel, ({ viewModel, props: { workspaceId, options, saved } }) => {
    const { text: sourceLabels, format } = useSourcesLabels();
    const text = sourceLabels.preference;
    const [sources, setSources] = useState<DraftRule[]>(() => saved
        ? saved.map(rule => ({ providerId: rule.providerId, hours: rule.maxAgeHours }))
        : options.filter(option => !option.isFixture).map(option => ({ providerId: option.providerId, hours: defaultAgeHours })));
    const [command] = SetPriceSourcePreference.use();
    const { busy, errors, succeeded } = viewModel.feedback;
    const save = (useDefault: boolean) => viewModel.save(command, workspaceId, sources, useDefault, text.fallback);
    const canSave = sources.length > 0 && sources.every(rule =>
        validAge(rule.hours) && options.some(option => option.providerId === rule.providerId));
    const move = (from: number, to: number) => setSources(current => {
        const next = [...current];
        [next[from], next[to]] = [next[to], next[from]];
        return next;
    });
    const available = options.filter(option => !sources.some(rule => rule.providerId === option.providerId));

    return <div className='sources-stack'>
        <p className='sources-text' role='status'>{saved ? text.custom : text.default}</p>
        <p className='sources-text sources-muted'>{text.explanation}</p>
        <ol className='sources-preference__list'>
            {sources.map((rule, index) => <PreferenceRow key={rule.providerId} rule={rule}
                option={options.find(candidate => candidate.providerId === rule.providerId)} busy={busy}
                first={index === 0} last={index === sources.length - 1}
                onMove={direction => move(index, index + direction)}
                onChange={hours => setSources(current => current.map(item => item.providerId === rule.providerId ? { ...item, hours } : item))}
                onRemove={() => setSources(current => current.filter(item => item.providerId !== rule.providerId))} />)}
        </ol>
        {available.length > 0 && <div className='sources-row sources-preference__row'>
            <span>{text.unranked}</span>
            {available.map(option => <Button key={option.providerId} variant='ghost' disabled={busy}
                onClick={() => setSources(current => [...current, { providerId: option.providerId, hours: defaultAgeHours }])}>
                {format.fill(text.add, { name: option.name })}{option.isFixture ? text.synthetic : ''}
            </Button>)}
        </div>}
        <div className='sources-row sources-preference__row'>
            <Button variant='solid' disabled={busy || !canSave} onClick={() => save(false)}>{text.saveCustom}</Button>
            <Button variant='ghost' disabled={busy || !saved} onClick={() => save(true)}>{text.restoreDefault}</Button>
        </div>
        {succeeded && <p className='sources-text' role='status'>{text.accepted}</p>}
        {errors.map(error => <div role='alert' key={error}><Message severity='error' text={error} live={false} /></div>)}
    </div>;
});

export const PriceSourceEditor = ({ workspaceId }: { workspaceId: Guid }) => {
    const [preference] = PriceSourcePreferenceForWorkspace.use({ workspaceId });
    const [options] = PriceSourceOptions.use();
    const saved = preference.data[0]?.sources;
    return <QueryState {...preference} hasData={preference.hasData}>
        <QueryState {...options} hasData={options.hasData}>
            {options.isSuccess && preference.isSuccess && <PreferenceForm key={JSON.stringify(saved) ?? 'default'}
                workspaceId={workspaceId} options={options.data} saved={saved} />}
        </QueryState>
    </QueryState>;
};
