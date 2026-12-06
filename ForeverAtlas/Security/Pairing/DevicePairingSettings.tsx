import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { Alert, Button, List, ListItem, ListItemText, Stack, Typography } from '@mui/material';
import { QueryState } from '../../Design/QueryState';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { SetLanAccess } from './Access/Access';
import { LocalPairingStatus, PairedDeviceSummary } from './Listing/Listing';
import { RevokeDevice } from './Revoking/Revoking';
import { createPairingCode } from './pairingApi';
import { pairingText } from './pairingText';

export const DevicePairingSettings = () => {
    const text = useTranslation(pairingText);
    const format = useMessageFormat();
    const [result, refresh] = LocalPairingStatus.use();
    const [access] = SetLanAccess.use();
    const [revoke] = RevokeDevice.use();
    const [confirm] = useConfirmationDialog();
    const [busy, setBusy] = useState(false);
    const [failure, setFailure] = useState<string>();
    const [code, setCode] = useState<string>();
    const status = result.data;

    const run = async (action: () => Promise<void>) => {
        setBusy(true);
        setFailure(undefined);
        try { await action(); }
        catch { setFailure(current => current ?? text.failed); }
        finally { setBusy(false); }
    };

    const changeAccess = () => run(async () => {
        const enable = !status.enabled;
        access.enabled = enable;
        const outcome = await access.execute();
        if (!enable || outcome.response?.applied) setCode(undefined);
        if (!outcome.isSuccess || !outcome.response?.applied)
            setFailure(!enable && outcome.response?.applied === false ? text.restrictionNotSaved : text.failed);
        await refresh();
    });

    const remove = (device: PairedDeviceSummary) => run(async () => {
        const answer = await confirm(text.revoke, format.fill(text.confirmRevoke, { name: device.name }), DialogButtons.YesNo);
        if (answer !== DialogResult.Yes) return;
        revoke.deviceId = device.id;
        const outcome = await revoke.execute();
        if (!outcome.isSuccess || !outcome.response?.applied)
            setFailure(outcome.response?.applied === false ? text.restrictionNotSaved : text.failed);
        await refresh();
    });

    const issue = () => run(async () => {
        setCode(undefined);
        setCode(await createPairingCode());
    });

    return <QueryState {...result}>
        {status?.lanUrl ? <Stack spacing={2} alignItems='flex-start'>
            {status.allowInsecureLan && <Alert severity='error'>{text.insecureLanWarning}</Alert>}
            <Alert severity='warning'>{text.lanWarning}</Alert>
            <Typography sx={{ overflowWrap: 'anywhere' }}>{text.lanUrl}: {status.lanUrl}</Typography>
            <Button variant='outlined' disabled={busy} onClick={changeAccess}>{status.enabled ? text.disable : text.enable}</Button>
            {!status.enabled && <Typography>{text.disabled}</Typography>}
            {status.enabled && (status.canCreateCode
                ? <Button variant='outlined' disabled={busy} onClick={issue}>{text.createCode}</Button>
                : <Typography>{text.limit}</Typography>)}
            {status.enabled && code && <Alert severity='info' role='status'>
                <Typography component='p'>{text.codeHelp}</Typography>
                <Typography component='code' variant='h5'>{code}</Typography>
            </Alert>}
            <Button disabled={busy || result.isPerforming} onClick={() => run(async () => { await refresh(); })}>{text.refresh}</Button>
            {status.devices.length === 0 ? <Typography>{text.empty}</Typography> : <List sx={{ width: '100%' }}>
                {status.devices.map(device => <ListItem key={String(device.id)} disableGutters sx={{ flexWrap: 'wrap', columnGap: 2 }}>
                    <ListItemText primary={device.name} sx={{ overflowWrap: 'anywhere' }} secondary={<>
                        {format.fill(text.created, { when: format.instant(device.createdAt) })}<br />
                        {format.fill(text.lastSeen, { when: format.instant(device.lastSeenAt) })}<br />
                        {format.fill(text.expires, { when: format.instant(device.expiresAt) })}
                    </>} />
                    <Button color='error' aria-label={`${text.revoke}: ${device.name}`} disabled={busy} onClick={() => remove(device)}>{text.revoke}</Button>
                </ListItem>)}
            </List>}
            {failure && <Alert severity='error'>{failure}</Alert>}
        </Stack> : <Typography>{text.notConfigured}</Typography>}
    </QueryState>;
};
