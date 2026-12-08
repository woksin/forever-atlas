// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import type { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { QueryState } from '../../../Design/QueryState';
import { EvidenceAgeLimitsInWorkspace } from '../../../Settings/Evidence/Preferences/Preferences';
import { welcomeBackText } from '../welcomeBackText';
import { SetWelcomeBackThreshold } from './Preferences';
import { WelcomeBackThresholdPanelViewModel } from './WelcomeBackThresholdPanelViewModel';
import './WelcomeBackThresholdPanel.css';

export const defaultWelcomeBackDays = 14;
export const welcomeBackSettingPath = '/settings#welcome-back';

export const WelcomeBackThresholdPanel = withViewModel<WelcomeBackThresholdPanelViewModel, { workspaceId: Guid }>(WelcomeBackThresholdPanelViewModel, ({ viewModel: threshold, props: { workspaceId } }) => {
    const { setting: text } = useTranslation(welcomeBackText);
    const [query] = EvidenceAgeLimitsInWorkspace.use({ workspaceId });
    const [command] = SetWelcomeBackThreshold.use();
    const saved = query.data[0]?.limits.welcomeBackDays ?? defaultWelcomeBackDays;
    useEffect(() => threshold.setDraft(String(saved)), [threshold, saved]);

    return <QueryState {...query} hasData={query.hasData} isEmpty={false}>
        <form className='welcome-back-threshold' onSubmit={event => {
            event.preventDefault();
            if (threshold.isValid && !threshold.busy) void threshold.save(command, workspaceId, threshold.days, text.failure);
        }}>
            <p className='welcome-back-threshold__description'>{text.description}</p>
            <LabeledTextInput label={text.days} value={threshold.draft} onChange={value => threshold.setDraft(value)} help={text.range} inputMode='numeric' />
            <div className='welcome-back-threshold__actions'>
                <Button type='submit' variant='outline' disabled={threshold.busy || !threshold.isValid || threshold.days === saved} label={text.save} />
                <Button variant='ghost' disabled={threshold.busy} label={text.reset} onClick={() => void threshold.save(command, workspaceId, defaultWelcomeBackDays, text.failure)} />
            </div>
            {threshold.error && <div role='alert'><Message severity='error' text={threshold.error} live={false} /></div>}
        </form>
    </QueryState>;
});
