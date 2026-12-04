// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Button, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { LoadSampleFarmSessions } from './Sampling';
import { useCommandRunner } from '../../useCommandRunner';

/** Offered while the journal is empty: adds clearly marked synthetic sessions to explore the screen with. */
export const LoadSampleSessions = ({ workspaceId, characterId }: { workspaceId: string; characterId?: string }) => {
    const [command] = LoadSampleFarmSessions.use();
    const runner = useCommandRunner();

    const load = () => runner.run(() => {
        command.workspaceId = Guid.parse(workspaceId) as never;
        command.characterId = (characterId ? Guid.parse(characterId) : undefined) as never;
        return command.execute();
    }, 'The sample sessions could not be loaded.');

    return (
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' }}>
            <Typography color='text.secondary'>No sessions yet.</Typography>
            <Button variant='outlined' disabled={runner.busy} onClick={load}>Load synthetic sample sessions</Button>
            <Typography variant='caption' color='text.secondary'>Eight invented sessions, each marked as a sample in its note. They count in the ranking and the ledger like real ones.</Typography>
            {runner.error && <Alert severity='error' sx={{ width: '100%' }}>{runner.error}</Alert>}
        </Box>
    );
};
