// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { Button, Checkbox, TextInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ProfessionSpecialization, RecordProfessionSpecialization, SpecializationForProfession } from './Recording';
import { NoteEditorViewModel } from './NoteEditorViewModel';
import { specializationsText } from '../specializationsText';
import '../../professionsLayout.css';

interface Scope {
    workspaceId: Guid;
    characterId: Guid;
    professionKey: string;
}

const NoteEditor = withViewModel<NoteEditorViewModel, { scope: Scope; entry?: ProfessionSpecialization }>(NoteEditorViewModel, ({ viewModel: note, props: { entry } }) => {
    const { entry: text } = useTranslation(specializationsText);
    const format = useMessageFormat();
    const nameId = useId();
    const [command] = RecordProfessionSpecialization.use();
    const { busy, errors, succeeded } = note.feedback;
    const trainer = entry?.trainerEvidence;

    return (
        <form className='professions-stack' onSubmit={event => { event.preventDefault(); if (note.canSave) void note.save(command, false, text.failed); }}>
            <h3 className='professions-heading'>{text.heading}</h3>
            <p className='professions-text professions-text--body professions-text--secondary'>{text.unverified}</p>
            <p className='professions-text professions-text--body'>
                {entry ? `${entry.name} · ${trainer ? format.fill(text.observed, { trainer: trainer.trainer, date: format.dateTime(trainer.observedAt) }) : text.manual}` : text.unknown}
            </p>
            <div className='professions-field'>
                <label htmlFor={nameId}>{text.name}</label>
                <TextInput id={nameId} value={note.draftName} onChange={value => { note.name = value; }} disabled={busy} maxLength={128} />
            </div>
            <Checkbox label={text.trainer} checked={note.draftTrainer} onChange={checked => { note.useTrainer = checked; }} disabled={busy} />
            <div className='professions-row'>
                <Button type='submit' variant='outline' disabled={!note.canSave}>{text.save}</Button>
                {entry && <Button type='button' variant='ghost' onClick={() => { void note.save(command, true, text.failed); }} disabled={busy}>{text.clear}</Button>}
            </div>
            {succeeded && <p role='status' className='professions-text professions-text--body'>{text.saved}</p>}
            {errors.map(error => <Message key={error} severity='error' text={error} />)}
        </form>
    );
});

export const SpecializationNote = (scope: Scope) => {
    const [result] = SpecializationForProfession.use(scope);
    const row = result.isReady && result.hasData ? result.data?.[0] : undefined;
    return (
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
            {row && <NoteEditor scope={scope} entry={row.entry ?? undefined} />}
        </QueryState>
    );
};
