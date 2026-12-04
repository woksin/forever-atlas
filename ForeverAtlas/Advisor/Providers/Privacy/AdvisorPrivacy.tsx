// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Button, Checkbox, FormControlLabel, FormGroup, Stack, Typography } from '@mui/material';
import { dataClasses } from '../../advisorApi';

export const DataClassOptions = ({ offered, selected, disabled, onSelect }: {
    offered: number; selected: number; disabled: boolean; onSelect: (value: number) => void;
}) => <FormGroup>
    {dataClasses.filter(({ bit }) => (offered & bit) !== 0).map(({ bit, label }) =>
        <FormControlLabel key={bit} label={label} control={<Checkbox disabled={disabled} checked={(selected & bit) !== 0}
            onChange={() => onSelect(selected ^ bit)} />} />)}
</FormGroup>;

export const AdvisorPrivacy = ({ allowed, busy, onSave }: { allowed: number; busy: boolean; onSave: (value: number) => void }) => {
    const [draft, setDraft] = useState(allowed);
    return <Stack spacing={1}>
        <Typography variant='h3'>Workspace data sharing</Typography>
        <Typography color='text.secondary'>Everything is off initially. Allow only the data you want to include in previews. Nothing is sent until you confirm a specific preview.</Typography>
        <DataClassOptions offered={15} selected={draft} disabled={busy} onSelect={setDraft} />
        <Button sx={{ alignSelf: 'start' }} variant='outlined' disabled={busy || draft === allowed} onClick={() => onSave(draft)}>Save sharing settings</Button>
    </Stack>;
};
