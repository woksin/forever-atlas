// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, TextField } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { ArchiveProductionPlan } from '../Archiving/Archiving';
import { RenameProductionPlan } from '../Renaming/Renaming';
import { SavedPlan } from './Listing';
import { workshopText } from '../../workshopText';
import { stackedFormSx } from '../../../Design/responsive';

export const SavedPlanActions = ({ saved }: { saved: SavedPlan }) => {
    const { actions: text } = useTranslation(workshopText);
    const [draft, setDraft] = useState<string>();
    const [rename] = RenameProductionPlan.use();
    const [archive] = ArchiveProductionPlan.use();
    const runner = useCommandRunner(text.failure);
    const [confirm] = useConfirmationDialog();
    const [confirming, setConfirming] = useState(false);
    const [confirmationFailed, setConfirmationFailed] = useState(false);
    const busy = runner.busy || confirming;

    const renamePlan = async () => {
        if (busy || !draft?.trim()) return;
        const done = await runner.run(() => {
            rename.workspaceId = saved.workspaceId;
            rename.planId = saved.id;
            rename.name = draft.trim();
            return rename.execute();
        });
        if (done) setDraft(undefined);
    };
    const archivePlan = async () => {
        if (busy) return;
        setConfirming(true);
        setConfirmationFailed(false);
        try {
            const result = await confirm(text.archiveTitle,
                text.archiveBody, DialogButtons.YesNo);
            if (result !== DialogResult.Yes) return;
            await runner.run(() => {
                archive.workspaceId = saved.workspaceId;
                archive.planId = saved.id;
                return archive.execute();
            });
        } catch {
            setConfirmationFailed(true);
        } finally {
            setConfirming(false);
        }
    };

    return <>
        <Box component='form' onSubmit={event => { event.preventDefault(); void renamePlan(); }} sx={{ display: 'flex', alignItems: 'center', flexWrap: 'wrap', gap: 1, ...stackedFormSx }}>
            <TextField size='small' label={text.planName} value={draft ?? saved.name} onChange={event => setDraft(event.target.value)} slotProps={{ htmlInput: { maxLength: 120 } }} />
            <Button type='submit' variant='outlined' disabled={busy || !draft?.trim() || draft.trim() === saved.name}>{text.rename}</Button>
            <Button type='button' onClick={() => { void archivePlan(); }} disabled={busy}>{text.archive}</Button>
        </Box>
        {confirmationFailed && <Alert severity='error'>{text.confirmFailed}</Alert>}
        {runner.errors.length > 0 && <Alert severity='error'>{runner.errors.join(' ')}</Alert>}
    </>;
};
