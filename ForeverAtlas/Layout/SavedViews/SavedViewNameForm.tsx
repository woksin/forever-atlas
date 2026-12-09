// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { type ReactNode, useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, TextInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { maxSavedViewNameLength } from './savedViewStorage';
import { savedViewsText } from './savedViewsText';
import './SavedViews.css';

interface SavedViewNameFormProps {
    initialName?: string;
    children?: ReactNode;
    onSave: (name: string) => boolean;
    onClose: () => void;
}

export const SavedViewNameForm = ({ initialName = '', children, onSave, onClose }: SavedViewNameFormProps) => {
    const text = useTranslation(savedViewsText);
    const nameId = useId();
    const [name, setName] = useState(initialName);
    const [failed, setFailed] = useState(false);
    const trimmed = name.trim();
    return (
        <form className='saved-views__name-form' onSubmit={event => {
            event.preventDefault();
            if (!trimmed || trimmed === initialName) return;
            if (onSave(trimmed)) onClose(); else setFailed(true);
        }}>
            <div className='saved-views__name-field'>
                <label htmlFor={nameId}>{text.name}</label>
                <TextInput id={nameId} autoFocus value={name} onChange={setName} maxLength={maxSavedViewNameLength} />
            </div>
            {children}
            <Button type='submit' size='small' variant='outline' disabled={!trimmed || trimmed === initialName} label={text.save} />
            <Button type='button' size='small' variant='ghost' onClick={onClose} label={text.cancel} />
            {failed && <div className='saved-views__failure'><Message severity='error' text={text.saveFailed} /></div>}
        </form>
    );
};
