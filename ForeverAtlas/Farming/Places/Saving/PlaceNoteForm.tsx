// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, type FormEvent } from 'react';
import { Button, TextArea } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { withViewModel, type IViewContext } from '@cratis/arc.react.mvvm';
import { attachmentKinds, type AttachmentType } from '../attachmentLinks';
import type { PlaceAttachment } from '../PlaceAttachment';
import type { PlaceNoteGoal, PlaceNoteRow } from '../Listing/Listing';
import { placeNotesText } from '../placeNotesText';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { PlaceNoteFormViewModel } from './PlaceNoteFormViewModel';
import { SavePlaceNote } from './Saving';
import '../placeNotes.css';

interface Props {
    workspaceId: Guid;
    goals: PlaceNoteGoal[];
    row?: PlaceNoteRow;
    initialAttachment?: PlaceAttachment;
    onDone: () => void;
}

const PlaceNoteFormView = ({ viewModel, props: { workspaceId, goals, row, onDone } }: IViewContext<PlaceNoteFormViewModel, Props>) => {
    const text = useTranslation(placeNotesText);
    const noteId = useId();
    const [command] = SavePlaceNote.use();
    const { zone, x, y, note, kind, key, busy, errors, xValue, yValue, attachmentKey, zoneText, validZone, validItem } = viewModel;
    const archivedGoal = viewModel.archivedGoal(goals);
    const knownGoal = viewModel.knownGoal(goals);
    const valid = viewModel.isValid(goals);

    const save = async (event: FormEvent) => {
        event.preventDefault();
        if (await viewModel.save(workspaceId, goals, command, text.saveFailed)) onDone();
    };

    return (
        <form className='place-notes__form' onSubmit={event => void save(event)}>
            <div className='place-notes__stack'>
                <h3 className='place-notes__heading'>{row ? text.edit : text.add}</h3>
                <LabeledTextInput required label={text.zone} value={zone} onChange={value => { viewModel.zone = value; }} maxLength={80}
                    invalid={!!zoneText && !validZone} help={text.zoneHint} />
                <div className='place-notes__coordinates'>
                    <LabeledTextInput label={text.x} value={x} onChange={value => { viewModel.x = value; }} inputMode='decimal' maxLength={32}
                        error={Number.isNaN(xValue) ? text.coordinateError : undefined} />
                    <LabeledTextInput label={text.y} value={y} onChange={value => { viewModel.y = value; }} inputMode='decimal' maxLength={32}
                        error={Number.isNaN(yValue) ? text.coordinateError : undefined} />
                </div>
                <div className='labeled-field'>
                    <label htmlFor={noteId}>{text.note}</label>
                    <TextArea id={noteId} required rows={2} value={note} onChange={value => { viewModel.note = value; }} maxLength={400} />
                </div>
                <LabeledDropdown label={text.attach} value={kind} onChange={(next: AttachmentType | '') => viewModel.chooseKind(next)}
                    options={[{ value: '' as AttachmentType | '', label: text.none }, ...(Object.keys(attachmentKinds) as AttachmentType[]).map(name => ({ value: name as AttachmentType | '', label: text[name] }))]} />
                {kind === 'goal' ? (
                    <LabeledDropdown label={text.goal} value={knownGoal || archivedGoal ? key : ''} onChange={value => { viewModel.key = value; }}
                        options={[{ value: '', label: '—' }, ...(archivedGoal ? [{ value: key, label: text.missingGoal }] : []), ...goals.map(goal => ({ value: goal.id.toString(), label: goal.name }))]} />
                ) : kind && <LabeledTextInput required label={kind === 'item' ? text.itemId : text.label} value={key} onChange={value => { viewModel.key = value; }}
                    invalid={kind === 'item' && !!attachmentKey && !validItem} maxLength={kind === 'item' ? 10 : 100} inputMode={kind === 'item' ? 'numeric' : 'text'} />}
                {errors.map((error, index) => <Message key={index} severity='error' text={error} />)}
                <div className='place-notes__row'>
                    <Button type='submit' disabled={!valid || busy}>{text.save}</Button>
                    <Button variant='ghost' onClick={onDone} disabled={busy}>{text.cancel}</Button>
                </div>
            </div>
        </form>
    );
};

export const PlaceNoteForm = withViewModel(PlaceNoteFormViewModel, PlaceNoteFormView);
