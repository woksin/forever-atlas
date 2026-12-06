import { asCommandFormField, type WrappedFieldProps } from '@cratis/arc.react/commands';
import { DatePickerInput } from '@cratis/components/Common';
import { DateOnly } from '@cratis/fundamentals';

// CalendarField binds a JS Date, while this command accepts a calendar date with no offset.
export const TargetDateField = asCommandFormField<WrappedFieldProps<DateOnly | undefined> & { label: string }>(
    ({ id, label, value, invalid, onBlur, onChange }) => <DatePickerInput id={id} aria-label={label} aria-invalid={invalid}
        value={value?.toDate() ?? null} onBlur={onBlur} onChange={day => onChange(day ? DateOnly.fromDate(day) : undefined)} />,
    { defaultValue: undefined },
);
