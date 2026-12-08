// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, type CSSProperties } from 'react';
import { TextInput, type TextInputProps } from '@cratis/components/Common';
import './LabeledField.css';

export interface LabeledTextInputProps extends Omit<TextInputProps, 'id' | 'aria-describedby'> {
    label: string;
    /** Helper text, kept associated with the input. */
    help?: string;
    /** Error text; marks the input invalid and is kept associated with it. */
    error?: string;
    /** Width of the field from 600px up, as a CSS length. Full width below it. */
    width?: string;
}

/** A visible label, a Components text input and optional help or error text, wired together by id. */
export const LabeledTextInput = ({ label, help, error, width, className, style, invalid, required, ...input }: LabeledTextInputProps) => {
    const id = useId();
    const describedBy = [help && `${id}-help`, error && `${id}-error`].filter(Boolean).join(' ') || undefined;
    return (
        <div className={className ? `labeled-field ${className}` : 'labeled-field'} data-kind='text'
            style={width ? { ...style, '--labeled-field-width': width } as CSSProperties : style}>
            <label htmlFor={id}>{label}{required && <span className='labeled-field__required' aria-hidden='true'> *</span>}</label>
            <TextInput {...input} id={id} required={required} invalid={invalid || !!error} aria-describedby={describedBy} />
            {help && <small id={`${id}-help`} className='labeled-field__help'>{help}</small>}
            {error && <small id={`${id}-error`} className='labeled-field__error'>{error}</small>}
        </div>
    );
};
