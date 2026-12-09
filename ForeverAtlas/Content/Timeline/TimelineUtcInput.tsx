// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { parseUtcInput } from '../labels';

interface TimelineUtcInputProps {
    title: string;
    name: string;
    required?: boolean;
    onReadyChange?: (ready: boolean) => void;
}

// Keep the native wall-clock editor: the labelled value denotes UTC, not the browser's local time.
export const TimelineUtcInput = ({ title, name, required, onReadyChange }: TimelineUtcInputProps) => (
    <label className='timeline-command-field'>
        <span className='timeline-command-label'>{title}</span>
        <input className='timeline-command-date' type='datetime-local' name={name} required={required}
            onChange={onReadyChange && (event => onReadyChange(!!parseUtcInput(event.currentTarget.value)))} />
    </label>
);

export const resetTimelineUtcInput = (form: HTMLFormElement, name: string) => {
    const input = form.elements.namedItem(name);
    if (input instanceof HTMLInputElement) input.value = '';
};
