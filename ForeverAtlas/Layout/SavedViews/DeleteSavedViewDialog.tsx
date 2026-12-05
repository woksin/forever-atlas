// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons } from '@cratis/arc.react/dialogs';
import { Dialog, DialogInitialFocus } from '@cratis/components/Dialogs';
import { Alert, Typography } from '@mui/material';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { savedViewsText } from './savedViewsText';

interface DeleteSavedViewDialogProps {
    name: string;
    onDelete: () => boolean;
    onClose: () => void;
}

export const DeleteSavedViewDialog = ({ name, onDelete, onClose }: DeleteSavedViewDialogProps) => {
    const text = useTranslation(savedViewsText);
    const { fill } = useMessageFormat();
    const [failed, setFailed] = useState(false);
    return (
        <Dialog title={text.deleteTitle} buttons={DialogButtons.OkCancel} okLabel={text.deleteConfirm}
            cancelLabel={text.cancel} initialFocus={DialogInitialFocus.Cancel}
            onCancel={() => { onClose(); return true; }} onConfirm={() => {
                if (onDelete()) {
                    onClose();
                    return true;
                }
                setFailed(true);
                return false;
            }}>
            <Typography>{fill(text.deleteBody, { name })}</Typography>
            {failed && <Alert severity='error'>{text.deleteFailed}</Alert>}
        </Dialog>
    );
};
