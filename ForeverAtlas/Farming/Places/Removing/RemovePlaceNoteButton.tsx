// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { withViewModel, type IViewContext } from '@cratis/arc.react.mvvm';
import type { PlaceNoteRow } from '../Listing/Listing';
import { placeNotesText } from '../placeNotesText';
import { RemovePlaceNote } from './Removing';
import { RemovePlaceNoteButtonViewModel } from './RemovePlaceNoteButtonViewModel';
import '../placeNotes.css';

const RemovePlaceNoteButtonView = ({ viewModel, props: { workspaceId, row } }:
    IViewContext<RemovePlaceNoteButtonViewModel, { workspaceId: Guid; row: PlaceNoteRow }>) => {
    const text = useTranslation(placeNotesText);
    const [remove] = RemovePlaceNote.use();
    const { confirming, busy, succeeded, errors } = viewModel;
    const submit = () => viewModel.remove(workspaceId, row, remove, text.removeFailed);
    return confirming ? (
        <div className='place-notes__entry'>
            <div role='alert'><Message severity='warn' text={text.confirmRemove} live={false} /></div>
            {errors.map((error, index) => <Message key={index} severity='error' text={error} />)}
            <div className='place-notes__row'>
                <Button size='small' variant='ghost' tone='critical' disabled={busy || succeeded} onClick={() => void submit()}>{text.remove}</Button>
                <Button size='small' variant='ghost' disabled={busy || succeeded} onClick={() => { viewModel.confirming = false; }}>{text.cancel}</Button>
            </div>
        </div>
    ) : <Button size='small' variant='ghost' tone='critical' onClick={() => { viewModel.confirming = true; }}>{text.remove}</Button>;
};

export const RemovePlaceNoteButton = withViewModel(RemovePlaceNoteButtonViewModel, RemovePlaceNoteButtonView);
