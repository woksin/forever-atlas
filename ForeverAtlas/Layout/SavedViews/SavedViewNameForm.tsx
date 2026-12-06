// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { type ReactNode, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, TextField } from '@mui/material';
import { maxSavedViewNameLength } from './savedViewStorage';
import { savedViewsText } from './savedViewsText';

interface SavedViewNameFormProps {
    initialName?: string;
    children?: ReactNode;
    onSave: (name: string) => boolean;
    onClose: () => void;
}

export const SavedViewNameForm = ({ initialName = '', children, onSave, onClose }: SavedViewNameFormProps) => {
    const text = useTranslation(savedViewsText);
    const [name, setName] = useState(initialName);
    const [failed, setFailed] = useState(false);
    const trimmed = name.trim();
    return (
        <Box component='form' onSubmit={event => {
            event.preventDefault();
            if (!trimmed || trimmed === initialName) return;
            if (onSave(trimmed)) onClose(); else setFailed(true);
        }} sx={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 1 }}>
            <TextField autoFocus fullWidth size='small' label={text.name} value={name} onChange={event => setName(event.target.value)}
                slotProps={{ htmlInput: { maxLength: maxSavedViewNameLength } }} sx={{ maxWidth: 320 }} />
            {children}
            <Button type='submit' size='small' variant='outlined' disabled={!trimmed || trimmed === initialName}>{text.save}</Button>
            <Button type='button' size='small' onClick={onClose}>{text.cancel}</Button>
            {failed && <Alert severity='error' sx={{ flexBasis: '100%' }}>{text.saveFailed}</Alert>}
        </Box>
    );
};
