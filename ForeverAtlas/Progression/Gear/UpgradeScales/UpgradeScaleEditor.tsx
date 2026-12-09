// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Dropdown } from '@cratis/components/Dropdown';
import { Button, TextArea, TextInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { withViewModel, type IViewContext } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { UpgradeScalesInWorkspace } from './UpgradeScaleBook';
import { SaveUpgradeScale } from './Saving/Saving';
import { ScaleFormViewModel } from './ScaleFormViewModel';
import { PawnScaleImport } from './PawnScaleImport';
import { PawnScaleExport } from './PawnScaleExport';
import { gearText } from '../gearText';
import '../Gear.css';

type Scale = ReturnType<typeof UpgradeScalesInWorkspace.use>[0]['data'][number]['scales'][number];

const example = 'ITEM_MOD_STAMINA_SHORT = 1\nITEM_MOD_STRENGTH_SHORT = 0.5';

type ScaleFormProps = { workspaceId: Guid; scale?: Scale; onSaved: (id: string) => void };

const ScaleFormView = ({ viewModel, props: { workspaceId, scale, onSaved } }: IViewContext<ScaleFormViewModel, ScaleFormProps>) => {
    const { scales: text } = useTranslation(gearText);
    const id = useId();
    // React restores controlled inputs at event exit, before Arc's deferred observation.
    const [name, setName] = useState(() => { viewModel.begin(scale); return viewModel.name; });
    const [weightText, setWeightText] = useState(() => viewModel.weightText);
    const [save] = SaveUpgradeScale.use();
    const { saving, weights } = viewModel;
    const editName = (value: string) => { setName(value); viewModel.name = value; };
    const editWeights = (value: string) => { setWeightText(value); viewModel.weightText = value; };
    const submit = async () => {
        const savedId = await viewModel.save(save, workspaceId, scale ? String(scale.id) : undefined, text.saveFailed);
        if (savedId) onSaved(savedId);
    };

    return (
        <form className='gear-stack' onSubmit={event => { event.preventDefault(); void submit(); }}>
            <div className='gear-field'>
                <label htmlFor={`${id}-name`}>{text.name}</label>
                <TextInput id={`${id}-name`} value={name} maxLength={80} onChange={editName} />
            </div>
            <div className='gear-field'>
                <label htmlFor={`${id}-weights`}>{text.weights}</label>
                <TextArea id={`${id}-weights`} rows={4} value={weightText} invalid={!weights} aria-describedby={`${id}-weights-help`} onChange={editWeights} />
                <span id={`${id}-weights-help`} className={weights ? 'gear-help' : 'gear-help gear-help--error'}>{weights ? text.weightsHelp : text.weightsInvalid}</span>
            </div>
            <div className='gear-row'>
                <Button type='submit' disabled={!viewModel.canSave}>{text.save}</Button>
                {!scale && <Button variant='ghost' onClick={() => { editWeights(example); editName(text.exampleName); }}>{text.example}</Button>}
            </div>
            {saving.errors.map(error => <Message key={error} severity='error' text={error} />)}
            {saving.succeeded && <p role='status' className='gear-text'>{text.saved}</p>}
        </form>
    );
};

const ScaleForm = withViewModel(ScaleFormViewModel, ScaleFormView);

export const UpgradeScaleEditor = ({ workspaceId }: { workspaceId: Guid }) => {
    const { scales: text } = useTranslation(gearText);
    const [query] = UpgradeScalesInWorkspace.use({ workspaceId });
    const editId = useId();
    const [editing, setEditing] = useState('');
    const [pastingPawn, setPastingPawn] = useState(false);
    const scales = query.data[0]?.scales ?? [];
    const scale = scales.find(candidate => String(candidate.id) === editing);
    return (
        <section className='gear-stack'>
            <h2 className='gear-heading gear-heading--section'>{text.title}</h2>
            <p className='gear-text gear-muted'>{text.intro}</p>
            <QueryState {...query} hasData={query.hasData}>
                {pastingPawn
                    ? <PawnScaleImport key={workspaceId.toString()} workspaceId={workspaceId} onCancel={() => setPastingPawn(false)}
                        onSaved={id => { setEditing(id); setPastingPawn(false); }} />
                    : <div><Button onClick={() => setPastingPawn(true)}>{text.pastePawn}</Button></div>}
                <div className='gear-field'>
                    <label id={`${editId}-label`} htmlFor={editId}>{text.edit}</label>
                    <Dropdown<string | null> id={editId} aria-labelledby={`${editId}-label`} placeholder='' value={scale ? editing : ''}
                        onChange={value => setEditing(value ?? editing)}
                        options={[{ value: '', label: text.newEmpty }, ...scales.map(row => ({ value: String(row.id), label: row.name }))]} />
                </div>
                {editing && !scale ? <p className='gear-text gear-muted' role='status'>{text.waiting}</p>
                    : <ScaleForm key={editing} workspaceId={workspaceId} scale={scale} onSaved={setEditing} />}
                {scale && <PawnScaleExport key={String(scale.id)} name={scale.name} weights={scale.weights} />}
            </QueryState>
        </section>
    );
};
