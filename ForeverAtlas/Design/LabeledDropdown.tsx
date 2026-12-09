// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, type CSSProperties } from 'react';
import { Dropdown } from '@cratis/components/Dropdown';
import './LabeledField.css';

export interface LabeledDropdownOption<T extends string | number> {
    value: T;
    label: string;
    /** Shown but not selectable, e.g. a placeholder row. */
    disabled?: boolean;
}

export interface LabeledDropdownProps<T extends string | number> {
    label: string;
    value: T;
    onChange: (value: T) => void;
    options: readonly LabeledDropdownOption<T>[];
    /** Helper text, kept associated with the control. */
    help?: string;
    /** Error text; marks the control invalid and is kept associated with it. */
    error?: string;
    /** Marks the control invalid without error text. */
    invalid?: boolean;
    /** Minimum width of the field, as a CSS length. */
    width?: string;
    /** Native form field name, for forms read through `FormData`. */
    name?: string;
    /** Announced as required through aria-required, with a visible marker in the label. */
    required?: boolean;
    /** Accessible name when it must carry more context than the visible label; replaces the label association. */
    'aria-label'?: string;
    autoFocus?: boolean;
    disabled?: boolean;
    className?: string;
    style?: CSSProperties;
}

// The listbox cannot hold an empty-string key, so '' ("any", "none") travels as a named sentinel; callers keep ''.
const none = '\u0000none';
const toKey = <T extends string | number>(value: T): T | string => value === '' ? none : value;

/** A single choice from a small known set: a visible label, a Components Dropdown and optional help or error text, wired by id. */
export const LabeledDropdown = <T extends string | number>({
    label, value, onChange, options, help, error, invalid, width, name, required, 'aria-label': ariaLabel, autoFocus, disabled, className, style,
}: LabeledDropdownProps<T>) => {
    const id = useId();
    const describedBy = [help && `${id}-help`, error && `${id}-error`].filter(Boolean).join(' ') || undefined;
    return (
        <div className={className ? `labeled-field ${className}` : 'labeled-field'} data-kind='dropdown'
            style={width ? { ...style, '--labeled-field-width': width } as CSSProperties : style}>
            <label id={`${id}-label`} htmlFor={id}>{label}{required && <span className='labeled-field__required' aria-hidden='true'> *</span>}</label>
            <Dropdown<T | string | null> id={id} aria-label={ariaLabel} aria-labelledby={ariaLabel ? undefined : `${id}-label`} aria-describedby={describedBy} placeholder=''
                invalid={invalid || !!error} disabled={disabled}
                value={toKey(value)} onChange={next => { if (next != null) onChange((next === none ? '' : next) as T); }}
                options={options.map(option => ({ value: toKey(option.value), label: option.label, ...(option.disabled && { disabled: true }) }))}
                pt={autoFocus || required ? { trigger: { ...(autoFocus && { autoFocus: true }), ...(required && { 'aria-required': true }) } } : undefined} />
            {name && <input type='hidden' name={name} value={String(value)} />}
            {help && <small id={`${id}-help`} className='labeled-field__help'>{help}</small>}
            {error && <small id={`${id}-error`} className='labeled-field__error'>{error}</small>}
        </div>
    );
};
