// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, FormControlLabel, Switch, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { SetAvailabilityPolicy } from './Policy';
import { PolicyInWorkspace } from '../Listing/Listing';
import { useCommandRunner } from '../../../Design/useCommandRunner';

/** The defaults of a workspace that never chose: mail counts, unsold listings do not (ADR 0027). */
export const defaultAvailabilityPolicy = { countMailAttachments: true, countUnsoldListings: false };

export interface AvailabilityPolicyEditorProps {
    workspaceId: Guid;
}

/**
 * Chooses which non-bag stock the workspace counts as available. The choice is stored per workspace and read by
 * Inventory totals, transfers, Workshop, the shopping list and Today, so they always agree.
 */
export const AvailabilityPolicyEditor = ({ workspaceId }: AvailabilityPolicyEditorProps) => {
    const [policies] = PolicyInWorkspace.use({ workspaceId });
    const [command] = SetAvailabilityPolicy.use();
    const { busy, errors, run } = useCommandRunner('The availability setting could not be saved.');
    const current = policies.data[0] ?? defaultAvailabilityPolicy;

    const save = (countMailAttachments: boolean, countUnsoldListings: boolean) => run(() => {
        command.workspaceId = workspaceId;
        command.countMailAttachments = countMailAttachments;
        command.countUnsoldListings = countUnsoldListings;
        return command.execute();
    });

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
            <Typography variant='subtitle2'>What counts as available stock</Typography>
            <FormControlLabel
                control={<Switch checked={current.countMailAttachments} disabled={busy} onChange={event => save(event.target.checked, current.countUnsoldListings)} />}
                label='Count my mail attachments for the receiving character (in mailbox (snapshot))' />
            <Typography variant='caption' color='text.secondary'>
                Only from a fresh mail snapshot and never for cash on delivery. A mailbox is never offered to other characters without a transfer step.
            </Typography>
            <FormControlLabel
                control={<Switch checked={current.countUnsoldListings} disabled={busy} onChange={event => save(current.countMailAttachments, event.target.checked)} />}
                label='Count unsold listings as recoverable' />
            <Typography variant='caption' color='text.secondary'>
                Adds your own auction listings as a separate, lower-confidence column. They may sell, so no plan, transfer or shopping list uses them.
            </Typography>
            {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
        </Box>
    );
};
