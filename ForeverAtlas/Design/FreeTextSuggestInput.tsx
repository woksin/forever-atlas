// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState, type KeyboardEvent } from 'react';
import { Button, TextInput } from '@cratis/components/Common';
import { defaultMaxSuggestions, filterSuggestions, type SuggestOption } from './freeTextSuggestions';
import './LabeledField.css';
import './FreeTextSuggestInput.css';

interface FreeTextSuggestBase {
    /** Everything that can be suggested; typing narrows it and at most `maxOptions` are listed. */
    options: readonly SuggestOption[];
    maxOptions?: number;
    /** Visible label. Omit it when `aria-labelledby` or `aria-label` names the input. */
    label?: string;
    /** Helper or status text kept associated with the input and announced politely. */
    help?: string;
    invalid?: boolean;
    disabled?: boolean;
    placeholder?: string;
    id?: string;
    'aria-labelledby'?: string;
    'aria-label'?: string;
    className?: string;
}

export interface FreeTextSuggestSingleProps extends FreeTextSuggestBase {
    multiple?: false;
    /** The typed text. It is kept as typed, on blur too, whether or not it is one of the options. */
    text: string;
    onTextChange: (text: string) => void;
    /** Called when a suggestion is chosen from the list; the text is not replaced unless the owner does so. */
    onSelect?: (option: SuggestOption) => void;
}

export interface FreeTextSuggestMultipleProps extends FreeTextSuggestBase {
    multiple: true;
    /** Selected option keys. */
    selected: readonly string[];
    onSelectedChange: (keys: string[]) => void;
    /** Accessible name of the button that removes one selected option. */
    removeLabel: (option: SuggestOption) => string;
}

export type FreeTextSuggestInputProps = FreeTextSuggestSingleProps | FreeTextSuggestMultipleProps;

/**
 * A text input with type-to-filter suggestions. Unlike a combo box, typed text that is not a suggestion is a valid value
 * and survives blur. With `multiple`, typed text only filters and the chosen options are listed as removable chips.
 */
export const FreeTextSuggestInput = (props: FreeTextSuggestInputProps) => {
    const { options, maxOptions = defaultMaxSuggestions, label, help, invalid, disabled, placeholder, className } = props;
    const generated = useId();
    const inputId = props.id ?? `${generated}-input`;
    const listId = `${generated}-list`;
    const helpId = `${generated}-help`;
    const [filterText, setFilterText] = useState('');
    const [open, setOpen] = useState(false);
    const [activeIndex, setActiveIndex] = useState(-1);
    const multiple = props.multiple === true;
    const typed = props.multiple ? filterText : props.text;
    const selectedKeys = new Set(props.multiple ? props.selected : []);
    const suggestions = filterSuggestions(options, typed, maxOptions);
    const expanded = open && !disabled && suggestions.length > 0;
    const optionId = (index: number) => `${listId}-${index}`;

    const choose = (option: SuggestOption) => {
        if (props.multiple) {
            props.onSelectedChange(selectedKeys.has(option.key) ? props.selected.filter(key => key !== option.key) : [...props.selected, option.key]);
            setFilterText('');
        } else {
            props.onSelect?.(option);
            setOpen(false);
        }
        setActiveIndex(-1);
    };

    const change = (value: string) => {
        if (props.multiple) setFilterText(value); else props.onTextChange(value);
        setOpen(true);
        setActiveIndex(-1);
    };

    const onKeyDown = (event: KeyboardEvent<HTMLInputElement>) => {
        if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
            if (suggestions.length === 0) return;
            event.preventDefault();
            setOpen(true);
            const step = event.key === 'ArrowDown' ? 1 : -1;
            setActiveIndex(current => (current + step + suggestions.length) % suggestions.length);
        } else if (event.key === 'Enter' && expanded && activeIndex >= 0) {
            event.preventDefault();
            choose(suggestions[activeIndex]);
        } else if (event.key === 'Escape' && open) {
            event.preventDefault();
            setOpen(false);
            setActiveIndex(-1);
        }
    };

    const chips = props.multiple ? options.filter(option => selectedKeys.has(option.key)) : [];

    return (
        <div className={className ? `free-text-suggest ${className}` : 'free-text-suggest'}>
            {label && <label htmlFor={inputId}>{label}</label>}
            <TextInput id={inputId} role='combobox' aria-autocomplete='list' aria-expanded={expanded} aria-controls={expanded ? listId : undefined}
                aria-activedescendant={expanded && activeIndex >= 0 ? optionId(activeIndex) : undefined} autoComplete='off'
                aria-labelledby={props['aria-labelledby']} aria-label={props['aria-label']} aria-describedby={help ? helpId : undefined}
                value={typed} disabled={disabled} placeholder={placeholder} invalid={invalid}
                onChange={change} onKeyDown={onKeyDown} onFocus={() => setOpen(true)} onBlur={() => { setOpen(false); setActiveIndex(-1); }} />
            {expanded && (
                <ul id={listId} role='listbox' aria-multiselectable={multiple || undefined} aria-labelledby={props['aria-labelledby']} aria-label={props['aria-label'] ?? label} className='free-text-suggest__list'>
                    {suggestions.map((option, index) => (
                        <li key={option.key} id={optionId(index)} role='option' aria-selected={selectedKeys.has(option.key)} data-active={index === activeIndex}
                            className='free-text-suggest__option' onMouseDown={event => event.preventDefault()} onClick={() => choose(option)}>
                            {option.label}
                        </li>
                    ))}
                </ul>
            )}
            {help && <small id={helpId} className='free-text-suggest__help' data-invalid={invalid || undefined} aria-live='polite'>{help}</small>}
            {props.multiple && chips.length > 0 && (
                <ul className='free-text-suggest__chips'>
                    {chips.map(option => (
                        <li key={option.key}>
                            <Button variant='outline' size='small' disabled={disabled} aria-label={props.removeLabel(option)}
                                onClick={() => props.onSelectedChange(props.selected.filter(key => key !== option.key))}>{option.label} ×</Button>
                        </li>
                    ))}
                </ul>
            )}
        </div>
    );
};
