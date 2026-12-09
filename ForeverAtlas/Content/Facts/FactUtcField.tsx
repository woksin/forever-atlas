// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { asCommandFormField, type WrappedFieldProps } from '@cratis/arc.react/commands';
import { parseUtcInput } from '../labels';

// The label denotes UTC. The native editor must not reinterpret the wall-clock value in local time.
export const FactUtcField = asCommandFormField(({
    id, value, onChange, onBlur, invalid, required,
}: WrappedFieldProps<Date | undefined>) => (
    <input id={id} className='fact-command-date' type='datetime-local' required={required}
        aria-invalid={invalid || undefined} value={value?.toISOString().slice(0, -1) ?? ''}
        onChange={event => onChange(parseUtcInput(event.currentTarget.value))} onBlur={onBlur} />
), { defaultValue: undefined });
