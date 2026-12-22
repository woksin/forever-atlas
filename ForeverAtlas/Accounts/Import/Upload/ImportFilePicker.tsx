// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ChangeEvent, Ref } from 'react';
import './ImportForm.css';

/** A native label-wrapped file input: the label text names the control, and the input stays keyboard-operable. */
export const ImportFilePicker = ({ label, accept, disabled, inputRef, onChange }: {
    label: string;
    accept: string;
    disabled?: boolean;
    inputRef?: Ref<HTMLInputElement>;
    onChange: (event: ChangeEvent<HTMLInputElement>) => void;
}) => (
    <label className='import-form__file' aria-disabled={disabled || undefined}>
        <span>{label}</span>
        <input ref={inputRef} className='import-form__file-input' type='file' accept={accept} disabled={disabled} onChange={onChange} />
    </label>
);
