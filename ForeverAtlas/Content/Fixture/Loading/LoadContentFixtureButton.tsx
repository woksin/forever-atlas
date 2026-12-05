// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button } from '@mui/material';
import { contentText } from '../../contentText';
import { LoadContentFixture } from './Loading';
import { runCommand } from '../../runCommand';

/** Loads the synthetic content timeline. Safe to press again: only missing fixture rows are added. */
export const LoadContentFixtureButton = () => {
    const { fixtureButton } = useTranslation(contentText);
    const [command] = LoadContentFixture.use();
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState<string>();

    const load = async () => {
        setBusy(true);
        setError(await runCommand(command, fixtureButton.failed));
        setBusy(false);
    };

    return (
        <Box>
            <Button variant='outlined' onClick={load} disabled={busy}>{busy ? fixtureButton.loading : fixtureButton.load}</Button>
            {error && <Alert severity='error' sx={{ mt: 1 }}>{error}</Alert>}
        </Box>
    );
};
