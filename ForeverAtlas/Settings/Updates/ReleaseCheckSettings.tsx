// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { AtlasLink } from '../../Design/AtlasLink';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { CheckForNewerRelease, type ReleaseCheckResult } from './Checking/Checking';
import { ReleaseCheckStatus } from './Checking/ReleaseCheckStatus';
import { ReleaseCheckViewModel } from './ReleaseCheckViewModel';
import { type ReleaseChannelPreference, setReleaseChannel, useReleaseChannel } from './releaseChannelPreference';
import { updatesText } from './updatesText';
import './Updates.css';

const ReleaseResult = ({ outcome }: { outcome: ReleaseCheckResult }) => {
    const text = useTranslation(updatesText);
    const format = useMessageFormat();
    switch (outcome.status) {
        case ReleaseCheckStatus.disabled: return <div role='alert'><Message severity='info' text={text.disabled} live={false} /></div>;
        case ReleaseCheckStatus.noNewerRelease: return <div role='alert'><Message severity='info' text={text.noNewer} live={false} /></div>;
        case ReleaseCheckStatus.newerRelease: break;
        case ReleaseCheckStatus.unavailable:
        default: return <div role='alert'><Message severity='warn' text={text.unavailable} live={false} /></div>;
    }
    if (!outcome.release) return <div role='alert'><Message severity='warn' text={text.unavailable} live={false} /></div>;

    const { tag, name, prerelease, publishedAt, url } = outcome.release;
    const label = name && name !== tag ? `${name} (${tag})` : tag;
    return <div role='alert'><Message severity='info' live={false}>
        <p className='release-check__line'>{format.fill(text.newer, { release: label })}</p>
        <p className='release-check__detail'>
            {format.fill(text.published, { date: format.instant(publishedAt) })}{prerelease && ` · ${text.prerelease}`}
        </p>
        <AtlasLink href={url} target='_blank' rel='noopener noreferrer'>{text.openRelease}</AtlasLink>
    </Message></div>;
};

const ManualReleaseCheck = withViewModel<ReleaseCheckViewModel, { channel: ReleaseChannelPreference }>(ReleaseCheckViewModel, ({
    viewModel: checking, props: { channel },
}) => {
    const text = useTranslation(updatesText);
    const [command] = CheckForNewerRelease.use();
    const { busy, outcome } = checking;
    const helpId = useId();

    const check = () => checking.check(command, channel);

    return <div className='release-check__manual'>
        <p id={helpId} className='release-check__help'>{text.checkHelp}</p>
        <div><Button variant='outline' aria-describedby={helpId} disabled={busy} onClick={() => void check()} label={text.check} /></div>
        <div role='status'>{busy ? text.checking : outcome === 'unavailable'
            ? <div role='alert'><Message severity='warn' text={text.unavailable} live={false} /></div> : outcome && <ReleaseResult outcome={outcome} />}</div>
    </div>;
});

export const ReleaseCheckSettings = () => {
    const text = useTranslation(updatesText);
    const channel = useReleaseChannel();

    return <div className='release-check'>
        <LabeledDropdown<ReleaseChannelPreference> label={text.channel} value={channel} help={text.channelHelp}
            onChange={value => setReleaseChannel(value === 'beta' ? 'beta' : 'stable')}
            options={[{ value: 'stable', label: text.stable }, { value: 'beta', label: text.beta }]} />
        <ManualReleaseCheck key={channel} channel={channel} />
    </div>;
};
