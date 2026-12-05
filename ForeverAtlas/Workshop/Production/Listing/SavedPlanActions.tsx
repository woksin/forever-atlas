// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, TextField } from '@mui/material';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { ArchiveProductionPlan } from '../Archiving/Archiving';
import { RenameProductionPlan } from '../Renaming/Renaming';
import { SavedPlan } from './Listing';

export const SavedPlanActions = ({ saved }: { saved: SavedPlan }) => {
    const [draft, setDraft] = useState<string>();
    const [rename] = RenameProductionPlan.use();
    const [archive] = ArchiveProductionPlan.use();
    const runner = useCommandRunner('The production plan could not be updated.');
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
            const result = await confirm('Archive production plan?',
                'Archiving makes the saved plan read-only and hides it from the default list.', DialogButtons.YesNo);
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
        <Box component='form' onSubmit={event => { event.preventDefault(); void renamePlan(); }} sx={{ display: 'flex', alignItems: 'center', flexWrap: 'wrap', gap: 1 }}>
            <TextField size='small' label='Plan name' value={draft ?? saved.name} onChange={event => setDraft(event.target.value)} slotProps={{ htmlInput: { maxLength: 120 } }} />
            <Button type='submit' variant='outlined' disabled={busy || !draft?.trim() || draft.trim() === saved.name}>Rename</Button>
            <Button type='button' onClick={() => { void archivePlan(); }} disabled={busy}>Archive…</Button>
        </Box>
        {confirmationFailed && <Alert severity='error'>Could not open the archive confirmation.</Alert>}
        {runner.errors.length > 0 && <Alert severity='error'>{runner.errors.join(' ')}</Alert>}
    </>;
};
