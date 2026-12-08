// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, TextArea } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { withViewModel, type IViewContext } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { gearText, GearText } from '../gearText';
import type { PawnPreview } from './pawnScaleTag';
import { PawnScaleImportViewModel } from './PawnScaleImportViewModel';
import { SaveUpgradeScale } from './Saving/Saving';
import '../Gear.css';

interface Props {
    workspaceId: Guid;
    onSaved: (id: string) => void;
    onCancel: () => void;
}

const TagPreview = ({ name, mapped, ignored, text }: PawnPreview & { text: GearText['pawn'] }) => (
    <>
        <h3 className='gear-heading'>{fillTemplate(text.mappedFor, { name })}</h3>
        {mapped.length > 0 ? <ul className='gear-list gear-wrap'>
            {mapped.map(({ stat, token, weight }) => <li key={stat}>{stat} → {token} = {weight}</li>)}
        </ul> : <p className='gear-text'>{text.noMapped}</p>}
        {ignored.length > 0 && <div role='alert' className='gear-wrap'><Message severity='warn' live={false}>
            {text.notSaved}
            <ul className='gear-list'>
                {ignored.map(({ stat, value, reason }) => <li key={stat}>{stat} = {value} ({reason})</li>)}
            </ul>
        </Message></div>}
    </>
);

const PawnScaleImportView = ({ viewModel, props: { workspaceId, onSaved, onCancel } }: IViewContext<PawnScaleImportViewModel, Props>) => {
    const { pawn } = useTranslation(gearText);
    const tagId = useId();
    // React restores controlled inputs at event exit, before Arc's deferred observation.
    const [text, setText] = useState(() => viewModel.tag);
    const [save] = SaveUpgradeScale.use();
    const { saving } = viewModel;
    const result = viewModel.result(pawn);
    const preview = result?.kind === 'preview' ? result : undefined;
    const error = result?.kind === 'invalid' ? result.error : undefined;
    const type = (value: string) => {
        viewModel.type(value);
        setText(viewModel.tag);
    };
    const submit = async () => {
        const id = await viewModel.save(save, workspaceId, pawn, pawn.saveFailed);
        if (id) onSaved(id);
    };

    return (
        <form className='gear-stack' onSubmit={event => { event.preventDefault(); void submit(); }}>
            <div className='gear-field'>
                <label htmlFor={tagId}>{pawn.tagLabel}</label>
                <TextArea id={tagId} rows={4} value={text} disabled={saving.busy} invalid={!!error} aria-describedby={`${tagId}-help`}
                    onChange={type} />
                <span id={`${tagId}-help`} className={error ? 'gear-help gear-help--error' : 'gear-help'}>{error ?? pawn.tagHelp}</span>
            </div>
            {preview && <TagPreview {...preview} text={pawn} />}
            <div className='gear-row'>
                <Button type='submit' disabled={!viewModel.canSave(pawn)}>{pawn.create}</Button>
                <Button variant='ghost' onClick={onCancel} disabled={saving.busy}>{pawn.cancel}</Button>
            </div>
            {saving.errors.map(error => <Message key={error} severity='error' text={error} />)}
        </form>
    );
};

export const PawnScaleImport = withViewModel(PawnScaleImportViewModel, PawnScaleImportView);
