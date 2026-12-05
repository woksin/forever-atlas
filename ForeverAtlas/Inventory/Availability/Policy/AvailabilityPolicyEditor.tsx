// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, FormControlLabel, Switch, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { SetAvailabilityPolicy } from './Policy';
import { PolicyInWorkspace } from '../Listing/Listing';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { inventoryText } from '../../inventoryText';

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
    const { policy: text } = useTranslation(inventoryText);
    const [policies] = PolicyInWorkspace.use({ workspaceId });
    const [command] = SetAvailabilityPolicy.use();
    const { busy, errors, run } = useCommandRunner(text.saveFailed);
    const current = policies.data[0] ?? defaultAvailabilityPolicy;

    const save = (countMailAttachments: boolean, countUnsoldListings: boolean) => run(() => {
        command.workspaceId = workspaceId;
        command.countMailAttachments = countMailAttachments;
        command.countUnsoldListings = countUnsoldListings;
        return command.execute();
    });

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
            <Typography variant='subtitle2'>{text.title}</Typography>
            <FormControlLabel
                control={<Switch checked={current.countMailAttachments} disabled={busy} onChange={event => save(event.target.checked, current.countUnsoldListings)} />}
                label={text.mailLabel} />
            <Typography variant='caption' color='text.secondary'>
                {text.mailHelp}
            </Typography>
            <FormControlLabel
                control={<Switch checked={current.countUnsoldListings} disabled={busy} onChange={event => save(current.countMailAttachments, event.target.checked)} />}
                label={text.listingsLabel} />
            <Typography variant='caption' color='text.secondary'>
                {text.listingsHelp}
            </Typography>
            {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
        </Box>
    );
};
