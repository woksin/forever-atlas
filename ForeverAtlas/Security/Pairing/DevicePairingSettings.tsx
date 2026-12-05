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
    const [failed, setFailed] = useState(false);
    const [code, setCode] = useState<string>();
    const status = result.data;

    const run = async (action: () => Promise<boolean>) => {
        setBusy(true);
        setFailed(false);
        try { setFailed(!await action()); }
        catch { setFailed(true); }
        finally { setBusy(false); }
    };

    const changeAccess = () => run(async () => {
        access.enabled = !status.enabled;
        const outcome = await access.execute();
        if (outcome.response?.applied) setCode(undefined);
        await refresh();
        return outcome.isSuccess && outcome.response?.applied === true;
    });

    const remove = (device: PairedDeviceSummary) => run(async () => {
        const answer = await confirm(text.revoke, format.fill(text.confirmRevoke, { name: device.name }), DialogButtons.YesNo);
        if (answer !== DialogResult.Yes) return true;
        revoke.deviceId = device.id;
        const outcome = await revoke.execute();
        await refresh();
        return outcome.isSuccess && outcome.response?.applied === true;
    });

    const issue = () => run(async () => {
        setCode(undefined);
        setCode(await createPairingCode());
        return true;
    });

    return <QueryState {...result}>
        {status?.lanUrl ? <Stack spacing={2} alignItems='flex-start'>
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
            <Button disabled={busy || result.isPerforming} onClick={() => run(async () => { await refresh(); return true; })}>{text.refresh}</Button>
            {status.devices.length === 0 ? <Typography>{text.empty}</Typography> : <List sx={{ width: '100%' }}>
                {status.devices.map(device => <ListItem key={String(device.id)} disableGutters sx={{ flexWrap: 'wrap', columnGap: 2 }}>
                    <ListItemText primary={device.name} sx={{ overflowWrap: 'anywhere' }} secondary={<>
                        {format.fill(text.created, { when: format.instant(device.createdAt) })}<br />
                        {format.fill(text.lastSeen, { when: format.instant(device.lastSeenAt) })}
                    </>} />
                    <Button color='error' aria-label={`${text.revoke}: ${device.name}`} disabled={busy} onClick={() => remove(device)}>{text.revoke}</Button>
                </ListItem>)}
            </List>}
            {failed && <Alert severity='error'>{text.failed}</Alert>}
        </Stack> : <Typography>{text.notConfigured}</Typography>}
    </QueryState>;
};
