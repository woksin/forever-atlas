import { useEffect, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { Alert, Button, List, ListItem, ListItemText, Stack, Typography } from '@mui/material';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { RunBlizzardProbe } from './Probing/Probing';
import { BlizzardStatus, Check, ProfileReading, profileApi } from './Profile/profileApi';
import { blizzardText } from './blizzardText';

export const BlizzardSettings = ({ workspace }: { workspace?: string }) => {
    const text = useTranslation(blizzardText);
    const format = useMessageFormat();
    const [runProbe] = RunBlizzardProbe.use();
    const [confirm] = useConfirmationDialog();
    const [status, setStatus] = useState<BlizzardStatus>();
    const [reading, setReading] = useState<ProfileReading>();
    const [busy, setBusy] = useState(true);
    const callbackFailed = new URLSearchParams(window.location.search).get('blizzard') === 'failed';
    const [failure, setFailure] = useState(false);
    const lifetime = useRef<AbortController | null>(null);
    useEffect(() => {
        const controller = new AbortController();
        lifetime.current = controller;
        void profileApi.status(workspace, controller.signal).then(setStatus, () => {
            if (!controller.signal.aborted) setFailure(true);
        }).finally(() => { if (!controller.signal.aborted) setBusy(false); });
        return () => controller.abort();
    }, [workspace]);

    const run = async (action: (signal: AbortSignal) => Promise<void>) => {
        const signal = lifetime.current?.signal;
        if (!signal || signal.aborted || busy) return;
        setBusy(true);
        setFailure(false);
        try { await action(signal); }
        catch { if (!signal.aborted) setFailure(true); }
        finally { if (!signal.aborted) setBusy(false); }
    };

    const reload = async (signal: AbortSignal) => setStatus(await profileApi.status(workspace, signal));
    const start = async () => {
        if (!workspace || await confirm(text.link, text.consent, DialogButtons.YesNo) !== DialogResult.Yes) return;
        await run(async signal => {
            const { authorizationUrl } = await profileApi.begin(workspace, signal);
            window.location.assign(authorizationUrl);
        });
    };
    const result = ({ statusClass, answered, checkedAt }: Check) => [
        answered === null ? text.notChecked : answered ? text.answered : text.noAnswer,
        checkedAt ? (statusClass ? `HTTP ${statusClass}xx` : text.noResponse) : null,
        checkedAt ? format.instant(checkedAt) : null,
    ].filter(Boolean).join(' · ');

    return <Stack spacing={2} alignItems='flex-start' aria-busy={busy}>
        {failure && <Alert severity='warning' action={<Button disabled={busy} onClick={() => void run(reload)}>{text.retry}</Button>}>
            {text.failed}
        </Alert>}
        {callbackFailed && <Alert severity='info'>{text.linkFailed}</Alert>}
        {!status && busy && <Typography role='status'>{text.loading}</Typography>}
        {status && <>
            <Typography component='h3' variant='subtitle1'>{text.probe}</Typography>
            <Typography color='text.secondary'>{text.probeDetails}</Typography>
            {status.probeEnabled ? <>
                {!status.probe.length ? <Typography>{text.unverified}</Typography> : <List dense>
                    {status.probe.map(row => <ListItem key={`${row.endpoint}:${row.namespace ?? ''}`} disableGutters>
                        <ListItemText primary={[row.endpoint, row.namespace].filter(Boolean).join(' · ')} secondary={result(row)} />
                    </ListItem>)}
                </List>}
                <Button variant='outlined' disabled={busy} onClick={() => void run(async signal => {
                    const outcome = await runProbe.execute();
                    if (!outcome.isSuccess || !outcome.response?.completed) throw new Error('Probe not completed');
                    await reload(signal);
                })}>{text.run}</Button>
            </> : <Typography>{text.off} {text.unverified}</Typography>}
            {!workspace && status.probeEnabled && <Typography>{text.selectWorkspace}</Typography>}
            {workspace && (status.probeEnabled || status.hasLink) && <>
                <Typography component='h3' variant='subtitle1'>{text.profile}</Typography>
                <Typography>{status.canReadProfile ? text.linked : status.hasLink ? text.expired : text.unlinked}</Typography>
                {status.profileEnabled
                    ? <Button variant='outlined' disabled={busy} onClick={() => void start()}>{text.link}</Button>
                    : <Typography color='text.secondary'>{text.profileUnavailable}</Typography>}
                {status.hasLink && <Button disabled={busy} onClick={() => void run(async signal => {
                    await profileApi.unlink(workspace, signal);
                    setReading(undefined);
                    await reload(signal);
                })}>{text.unlink}</Button>}
                {status.canReadProfile && <Button disabled={busy} onClick={() => void run(async signal => {
                    setReading(undefined);
                    setReading(await profileApi.suggestions(workspace, signal));
                })}>{text.read}</Button>}
                {!reading && <Typography color='text.secondary'>{text.scopeDetails}</Typography>}
                {reading && <Stack spacing={1} role='status'>
                    <Typography>{reading.namespace} · {reading.scope} · {result(reading)}</Typography>
                    {reading.answered && (reading.suggestions.length ? <>
                        <Typography color='text.secondary'>{text.suggestionDetails}</Typography>
                        <List dense>
                            {reading.suggestions.map(item => <ListItem key={item.characterId} disableGutters>
                                <ListItemText primary={item.name}
                                    secondary={`${format.fill(text.level, { level: item.level })} · ${item.source} · ${format.instant(item.observedAt)}`} />
                            </ListItem>)}
                        </List>
                    </> : <Typography>{text.noSuggestions}</Typography>)}
                </Stack>}
            </>}
        </>}
    </Stack>;
};
