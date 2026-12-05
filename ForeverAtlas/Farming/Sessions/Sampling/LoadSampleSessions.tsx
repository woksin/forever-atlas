// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Button, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { farmingText } from '../../farmingText';
import { LoadSampleFarmSessions } from './Sampling';
import { useCommandRunner } from '../../useCommandRunner';

/** Offered while the journal is empty: adds clearly marked synthetic sessions to explore the screen with. */
export const LoadSampleSessions = ({ workspaceId, characterId }: { workspaceId: string; characterId?: string }) => {
    const [command] = LoadSampleFarmSessions.use();
    const runner = useCommandRunner();
    const { sample } = useTranslation(farmingText);

    const load = () => runner.run(() => {
        command.workspaceId = Guid.parse(workspaceId) as never;
        command.characterId = (characterId ? Guid.parse(characterId) : undefined) as never;
        return command.execute();
    }, sample.failed);

    return (
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' }}>
            <Typography color='text.secondary'>{sample.none}</Typography>
            <Button variant='outlined' disabled={runner.busy} onClick={load}>{sample.load}</Button>
            <Typography variant='caption' color='text.secondary'>{sample.note}</Typography>
            {runner.error && <Alert severity='error' sx={{ width: '100%' }}>{runner.error}</Alert>}
        </Box>
    );
};
