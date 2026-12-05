// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Button, Checkbox, FormControlLabel, Stack, Typography } from '@mui/material';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { AdvisorStatus, ConsentTarget } from '../../advisorApi';
import { advisorText } from '../../advisorText';
import { providerPolicy } from '../providerPolicy';

export const ExternalConsent = ({ status, busy, onAllow, onRevoke }: {
    status: AdvisorStatus; busy: boolean; onAllow: (target: ConsentTarget) => void; onRevoke: () => void;
}) => {
    const { consent: text, chat } = useTranslation(advisorText);
    const format = useMessageFormat();
    const [acknowledged, setAcknowledged] = useState(false);
    const { provider, consent, configurationRevision } = status;
    if (!provider) return null;
    if (provider.local) return <Alert severity='info'>{text.localNotice}</Alert>;
    const policy = providerPolicy(provider);
    return <Stack spacing={1} alignItems='start'>
        <Typography variant='h3'>{text.title}</Typography>
        {consent ? <>
            <Typography>{format.fill(text.allowedSince, { host: consent.host, date: format.instant(consent.consentedAt) })}</Typography>
            <Typography variant='caption'>{text.revokeHint}</Typography>
            <Button variant='outlined' disabled={busy} onClick={onRevoke}>{text.revoke}</Button>
        </> : <>
            <Alert severity='warning'>{format.fill(text.externalWarning, { host: provider.host })}{' '}
                {text.noRetentionGuarantee}{' '}
                {policy ? <a href={policy} target='_blank' rel='noreferrer'>{chat.privacyPolicy}</a> : chat.checkPolicy}
            </Alert>
            <FormControlLabel label={text.acknowledge} control={<Checkbox checked={acknowledged} disabled={busy}
                onChange={event => setAcknowledged(event.target.checked)} />} />
            <Button variant='outlined' disabled={busy || !acknowledged || !configurationRevision}
                onClick={() => configurationRevision && onAllow({ kind: provider.kind, host: provider.host, configurationRevision })}>
                {format.fill(text.allow, { host: provider.host })}
            </Button>
        </>}
    </Stack>;
};
