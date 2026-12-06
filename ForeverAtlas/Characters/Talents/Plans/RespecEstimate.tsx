// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { Box, TextField, Typography } from '@mui/material';
import { formatCopper } from '../../../Design/format';
import { talentPlansText } from './talentPlansText';

const fields = [
    { key: 'previousResets', initial: '0', step: '1' },
    { key: 'firstGold', initial: '1', step: '0.0001' },
    { key: 'secondGold', initial: '5', step: '0.0001' },
    { key: 'increaseGold', initial: '5', step: '0.0001' },
    { key: 'capGold', initial: '50', step: '0.0001' },
] as const;

const estimate = (values: string[]) => {
    if (!values.every((value, index) => (index === 0 ? /^\d{1,6}$/ : /^\d{1,6}(\.\d{1,4})?$/).test(value))) return undefined;
    const [count, first, second, increase, cap] = values.map((value, index) => Math.round(Number(value) * (index === 0 ? 1 : 10000)));
    if (first > second || second > cap) return undefined;
    return count === 0 ? first : Math.min(cap, second + (count - 1) * increase);
};

export const RespecEstimate = ({ needsReset }: { needsReset?: boolean }) => {
    const text = useTranslation(talentPlansText);
    const format = useMessageFormat();
    const [values, setValues] = useState<string[]>(() => fields.map(field => field.initial));
    const cost = estimate(values);
    return <Box sx={{ display: 'grid', gap: 1 }}>
        <Typography variant='subtitle2'>{text.respecTitle}</Typography>
        <Typography variant='body2'>{text.respecDescription}</Typography>
        <Typography variant='body2'>{needsReset === undefined ? text.resetUnknown : needsReset ? text.resetNeeded : text.resetNotNeeded}</Typography>
        <Box sx={{ display: 'grid', gap: 1, gridTemplateColumns: 'repeat(auto-fit, minmax(min(100%, 150px), 1fr))' }}>
            {fields.map(({ key, step }, index) => <TextField key={key} size='small' type='number' label={text[key]} value={values[index]}
                slotProps={{ htmlInput: { min: 0, step } }}
                onChange={event => setValues(values.map((value, at) => at === index ? event.target.value : value))} />)}
        </Box>
        <Typography variant='body2' aria-live='polite'>
            {cost === undefined ? text.invalidSchedule : format.fill(text.resetEstimate, { cost: formatCopper(cost, format.locale) })}
        </Typography>
    </Box>;
};
