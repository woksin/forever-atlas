// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, Button } from '@mui/material';
import { useLocation } from 'react-router-dom';
import { SavedViewNameForm } from './SavedViewNameForm';
import { savedViewPath } from './SavedViewPath';
import { useSavedViews } from './SavedViewsProvider';
import { savedViewsText } from './savedViewsText';

const SaveViewEditor = ({ onSave }: { onSave: (name: string) => boolean }) => {
    const text = useTranslation(savedViewsText);
    const [open, setOpen] = useState(false);
    const trigger = useRef<HTMLButtonElement>(null);
    const close = () => {
        setOpen(false);
        trigger.current?.focus();
    };
    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', alignItems: 'flex-end', gap: 1, mb: 1 }}>
            <Button ref={trigger} size='small' variant='outlined' aria-expanded={open} onClick={open ? close : () => setOpen(true)}>{text.saveCurrent}</Button>
            {open && <SavedViewNameForm onSave={onSave} onClose={close} />}
        </Box>
    );
};

export const SaveCurrentView = () => {
    const { workspaceId, create } = useSavedViews();
    const { pathname, search, key } = useLocation();
    const path = savedViewPath(pathname);
    if (!path || !workspaceId) return null;

    return <SaveViewEditor key={`${workspaceId}:${key}`} onSave={name => create(name, path, search)} />;
};
