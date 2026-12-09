// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Checkbox } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { AdvisorStatus, ConsentTarget } from '../../advisorApi';
import { advisorText } from '../../advisorText';
import { providerPolicy } from '../providerPolicy';
import '../../advisor.css';

export const ExternalConsent = ({ status, busy, onAllow, onRevoke }: {
    status: AdvisorStatus; busy: boolean; onAllow: (target: ConsentTarget) => void; onRevoke: () => void;
}) => {
    const { consent: text, chat } = useTranslation(advisorText);
    const format = useMessageFormat();
    const [acknowledged, setAcknowledged] = useState(false);
    const { provider, consent, configurationRevision } = status;
    if (!provider) return null;
    if (provider.local) return <div role='alert'><Message severity='info' text={text.localNotice} live={false} /></div>;
    const policy = providerPolicy(provider);
    return <div className='advisor-stack advisor-stack--start'>
        <h3 className='advisor-subheading'>{text.title}</h3>
        {consent ? <>
            <p className='advisor-text'>{format.fill(text.allowedSince, { host: consent.host, date: format.instant(consent.consentedAt) })}</p>
            <p className='advisor-text advisor-text--caption'>{text.revokeHint}</p>
            <Button variant='outline' disabled={busy} onClick={onRevoke}>{text.revoke}</Button>
        </> : <>
            <div role='alert'><Message severity='warn' live={false}>{format.fill(text.externalWarning, { host: provider.host })}{' '}
                {text.noRetentionGuarantee}{' '}
                {policy ? <a href={policy} target='_blank' rel='noreferrer'>{chat.privacyPolicy}</a> : chat.checkPolicy}
            </Message></div>
            <Checkbox label={text.acknowledge} checked={acknowledged} disabled={busy}
                onChange={setAcknowledged} />
            <Button variant='outline' disabled={busy || !acknowledged || !configurationRevision}
                onClick={() => configurationRevision && onAllow({ kind: provider.kind, host: provider.host, configurationRevision })}>
                {format.fill(text.allow, { host: provider.host })}
            </Button>
        </>}
    </div>;
};
