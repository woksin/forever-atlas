// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button } from '@mui/material';
import { LoadContentFixture } from './Loading';
import { runCommand } from '../../runCommand';

/** Loads the synthetic content timeline. Safe to press again: only missing fixture rows are added. */
export const LoadContentFixtureButton = () => {
    const [command] = LoadContentFixture.use();
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState<string>();

    const load = async () => {
        setBusy(true);
        setError(await runCommand(command, 'The content fixture could not be loaded.'));
        setBusy(false);
    };

    return (
        <Box>
            <Button variant='outlined' onClick={load} disabled={busy}>{busy ? 'Loading fixture…' : 'Load content fixture'}</Button>
            {error && <Alert severity='error' sx={{ mt: 1 }}>{error}</Alert>}
        </Box>
    );
};
