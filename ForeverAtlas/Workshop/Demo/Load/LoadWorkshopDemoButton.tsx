// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Button } from '@mui/material';
import { LoadWorkshopDemo } from './Load';

export interface LoadWorkshopDemoButtonProps {
    onLoaded: (workspaceId: string) => void;
}

/** Creates the synthetic workshop demo workspace and selects it. */
export const LoadWorkshopDemoButton = ({ onLoaded }: LoadWorkshopDemoButtonProps) => {
    const [command] = LoadWorkshopDemo.use();
    const [busy, setBusy] = useState(false);
    const [failed, setFailed] = useState(false);

    const load = async () => {
        setBusy(true);
        setFailed(false);
        try {
            const result = await command.execute();
            if (result.isSuccess && result.response) onLoaded(result.response.toString());
            else setFailed(true);
        } catch {
            setFailed(true);
        } finally {
            setBusy(false);
        }
    };

    return (
        <>
            <Button variant='outlined' onClick={load} disabled={busy}>{busy ? 'Loading demo…' : 'Load workshop demo workspace'}</Button>
            {failed && <Alert severity='error' sx={{ mt: 1 }}>The workshop demo workspace could not be loaded.</Alert>}
        </>
    );
};
