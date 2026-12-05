// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Checkbox, FormControlLabel, FormGroup, Stack, Typography } from '@mui/material';
import { dataClasses } from '../../advisorApi';
import { advisorText } from '../../advisorText';

export const DataClassOptions = ({ offered, selected, disabled, onSelect }: {
    offered: number; selected: number; disabled: boolean; onSelect: (value: number) => void;
}) => {
    const { dataClasses: labels } = useTranslation(advisorText);
    return <FormGroup>
        {dataClasses.filter(({ bit }) => (offered & bit) !== 0).map(({ bit, key }) =>
            <FormControlLabel key={bit} label={labels[key]} control={<Checkbox disabled={disabled} checked={(selected & bit) !== 0}
                onChange={() => onSelect(selected ^ bit)} />} />)}
    </FormGroup>;
};

export const AdvisorPrivacy = ({ allowed, busy, onSave }: { allowed: number; busy: boolean; onSave: (value: number) => void }) => {
    const { privacy: text } = useTranslation(advisorText);
    const [draft, setDraft] = useState(allowed);
    return <Stack spacing={1}>
        <Typography variant='h3'>{text.title}</Typography>
        <Typography color='text.secondary'>{text.intro}</Typography>
        <DataClassOptions offered={63} selected={draft} disabled={busy} onSelect={setDraft} />
        <Typography variant='caption' color='text.secondary'>{text.namesWarning}</Typography>
        <Button sx={{ alignSelf: 'start' }} variant='outlined' disabled={busy || draft === allowed} onClick={() => onSave(draft)}>{text.save}</Button>
    </Stack>;
};
