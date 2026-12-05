// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Button, Link, Stack, Typography } from '@mui/material';
import { Link as RouterLink } from 'react-router-dom';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import type { RaidPrepAssignment } from '../Readiness/Readiness';
import { raidPrepText } from '../raidPrepText';
import { AddRaidPrepToRestock } from './Restocking';

export const RaidPrepRestock = ({ workspaceId, assignment }: { workspaceId: Guid; assignment: RaidPrepAssignment }) => {
    const { restock: text } = useTranslation(raidPrepText);
    const runner = useCommandRunner();
    const [command, setValues] = AddRaidPrepToRestock.use();
    const [saved, setSaved] = useState(false);
    const restock = `/inventory?workspace=${workspaceId}&tab=restock&character=${assignment.characterId}`;

    const add = async () => {
        setSaved(false);
        setSaved(await runner.run(() => {
            setValues({ workspaceId, assignmentId: assignment.id });
            return command.execute();
        }, text.failure));
    };

    return (
        <Stack spacing={1} alignItems='flex-start'>
            <Typography variant='body2' color='text.secondary'>{text.help}</Typography>
            <Button size='small' variant='outlined' disabled={runner.busy} onClick={add}>{text.add}</Button>
            {runner.error && <Alert severity='error'>{text.failure}</Alert>}
            {saved && <Typography variant='body2' role='status'>{text.saved} <Link component={RouterLink} to={restock}>{text.open}</Link></Typography>}
        </Stack>
    );
};
