// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Button } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { LoadDemoWorkspace } from './Demo';
import { accountsText } from '../../accountsText';

export interface LoadDemoButtonProps {
    onLoaded: (workspaceId: string) => void;
}

export const LoadDemoButton = ({ onLoaded }: LoadDemoButtonProps) => {
    const { demo: text } = useTranslation(accountsText);
    const [command] = LoadDemoWorkspace.use();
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
            <Button variant='contained' onClick={load} disabled={busy}>{busy ? text.loading : text.load}</Button>
            {failed && <Alert severity='error' sx={{ mt: 1 }}>{text.failure}</Alert>}
        </>
    );
};
