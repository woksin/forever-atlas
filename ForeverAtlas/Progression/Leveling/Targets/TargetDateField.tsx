import { asCommandFormField, type WrappedFieldProps } from '@cratis/arc.react/commands';
import { DatePickerInput } from '@cratis/components/Common';
import { DateOnly } from '@cratis/fundamentals';

// The picker uses local dates; the Set command takes ISO calendar date text without an offset.
export const TargetDateField = asCommandFormField<WrappedFieldProps<string | undefined> & { label: string }>(
    ({ id, label, value, invalid, onBlur, onChange }) => <DatePickerInput id={id} aria-label={label} aria-invalid={invalid} invalid={invalid}
        value={value ? DateOnly.parse(value).toDate() : null} onBlur={onBlur} onChange={day => onChange(day ? DateOnly.fromDate(day).toString() : undefined)} />,
    { defaultValue: undefined },
);
