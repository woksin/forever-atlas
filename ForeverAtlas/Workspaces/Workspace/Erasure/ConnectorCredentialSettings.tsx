import { useState } from 'react';
import { Alert, Button, Stack, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { hasDirectLoopbackSession } from '../../../Security/localSession';
import { issueConnectorCredential, revokeConnectorCredential } from './connectorCredentialApi';
import { connectorCredentialText } from './connectorCredentialText';

export const ConnectorCredentialSettings = ({ workspace }: { workspace: string }) => {
    const text = useTranslation(connectorCredentialText);
    const [credential, setCredential] = useState<string | null>(null);
    const [busy, setBusy] = useState(false);
    const [failed, setFailed] = useState(false);
    const [revoked, setRevoked] = useState(false);

    if (!hasDirectLoopbackSession()) return null;

    const change = async (revoke: boolean) => {
        setBusy(true);
        setFailed(false);
        setRevoked(false);
        setCredential(null);
        try {
            if (revoke) {
                const success = await revokeConnectorCredential(workspace);
                setRevoked(success);
                setFailed(!success);
            } else {
                const issued = await issueConnectorCredential(workspace);
                setCredential(issued);
                setFailed(issued === null);
            }
        } catch { setFailed(true); }
        finally { setBusy(false); }
    };

    return <Stack gap={1}>
        <Typography variant='subtitle2'>{text.heading}</Typography>
        <Typography variant='body2'>{text.help}</Typography>
        <Stack direction='row' flexWrap='wrap' gap={1}>
            <Button variant='outlined' onClick={() => void change(false)} disabled={busy}>{text.create}</Button>
            <Button onClick={() => void change(true)} disabled={busy}>{text.revoke}</Button>
        </Stack>
        {credential && <>
            <Typography variant='body2'>{text.keyHelp}</Typography>
            <TextField label={text.key} value={credential} autoComplete='off' fullWidth slotProps={{ input: { readOnly: true } }} />
            <Button onClick={() => setCredential(null)}>{text.hide}</Button>
        </>}
        {revoked && <Alert severity='success'>{text.revoked}</Alert>}
        {failed && <Alert severity='error'>{text.failed}</Alert>}
    </Stack>;
};
