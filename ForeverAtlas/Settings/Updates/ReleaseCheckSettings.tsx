// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, Link, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { CheckForNewerRelease, type ReleaseCheckResult } from './Checking/Checking';
import { ReleaseChannel } from './Checking/ReleaseChannel';
import { ReleaseCheckStatus } from './Checking/ReleaseCheckStatus';
import { type ReleaseChannelPreference, setReleaseChannel, useReleaseChannel } from './releaseChannelPreference';
import { updatesText } from './updatesText';

const ReleaseResult = ({ outcome }: { outcome: ReleaseCheckResult }) => {
    const text = useTranslation(updatesText);
    const format = useMessageFormat();
    switch (outcome.status) {
        case ReleaseCheckStatus.disabled: return <Alert severity='info'>{text.disabled}</Alert>;
        case ReleaseCheckStatus.noNewerRelease: return <Alert severity='info'>{text.noNewer}</Alert>;
        case ReleaseCheckStatus.newerRelease: break;
        case ReleaseCheckStatus.unavailable:
        default: return <Alert severity='warning'>{text.unavailable}</Alert>;
    }
    if (!outcome.release) return <Alert severity='warning'>{text.unavailable}</Alert>;

    const { tag, name, prerelease, publishedAt, url } = outcome.release;
    const label = name && name !== tag ? `${name} (${tag})` : tag;
    return <Alert severity='info'>
        <Typography sx={{ overflowWrap: 'anywhere' }}>{format.fill(text.newer, { release: label })}</Typography>
        <Typography variant='body2'>
            {format.fill(text.published, { date: format.instant(publishedAt) })}{prerelease && ` · ${text.prerelease}`}
        </Typography>
        <Link href={url} target='_blank' rel='noopener noreferrer'>{text.openRelease}</Link>
    </Alert>;
};

const ManualReleaseCheck = ({ channel }: { channel: ReleaseChannelPreference }) => {
    const text = useTranslation(updatesText);
    const [command] = CheckForNewerRelease.use();
    const [busy, setBusy] = useState(false);
    const inFlight = useRef(false);
    const [outcome, setOutcome] = useState<ReleaseCheckResult | 'unavailable'>();
    const helpId = useId();

    const check = async () => {
        if (inFlight.current) return;
        inFlight.current = true;
        setBusy(true);
        setOutcome(undefined);
        try {
            command.channel = channel === 'beta' ? ReleaseChannel.beta : ReleaseChannel.stable;
            const result = await command.execute();
            setOutcome(result.isSuccess && result.response ? result.response : 'unavailable');
        } catch {
            setOutcome('unavailable');
        } finally {
            inFlight.current = false;
            setBusy(false);
        }
    };

    return <Stack spacing={1}>
        <Typography id={helpId} variant='body2' color='text.secondary'>{text.checkHelp}</Typography>
        <Box><Button variant='outlined' aria-describedby={helpId} disabled={busy} onClick={() => void check()}>{text.check}</Button></Box>
        <Box role='status'>{busy ? text.checking : outcome === 'unavailable'
            ? <Alert severity='warning'>{text.unavailable}</Alert> : outcome && <ReleaseResult outcome={outcome} />}</Box>
    </Stack>;
};

export const ReleaseCheckSettings = () => {
    const text = useTranslation(updatesText);
    const channel = useReleaseChannel();
    const selectId = useId();

    return <Stack spacing={2} alignItems='flex-start'>
        <TextField select id={selectId} size='small' label={text.channel} value={channel} helperText={text.channelHelp}
            onChange={event => setReleaseChannel(event.target.value === 'beta' ? 'beta' : 'stable')}>
            <MenuItem value='stable'>{text.stable}</MenuItem>
            <MenuItem value='beta'>{text.beta}</MenuItem>
        </TextField>
        <ManualReleaseCheck key={channel} channel={channel} />
    </Stack>;
};
