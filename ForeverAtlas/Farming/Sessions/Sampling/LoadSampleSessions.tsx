// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { farmingText } from '../../farmingText';
import { LoadSampleFarmSessions } from './Sampling';
import { LoadSampleSessionsViewModel } from './LoadSampleSessionsViewModel';
import './LoadSampleSessions.css';

/** Offered while the journal is empty: adds clearly marked synthetic sessions to explore the screen with. */
export const LoadSampleSessions = withViewModel<LoadSampleSessionsViewModel, { workspaceId: string; characterId?: string }>(LoadSampleSessionsViewModel, ({ viewModel: runner, props: { workspaceId, characterId } }) => {
    const [command] = LoadSampleFarmSessions.use();
    const { sample } = useTranslation(farmingText);

    const load = () => runner.load(command, workspaceId, characterId, sample.failed);

    return (
        <div className='load-sample-sessions'>
            <span className='load-sample-sessions__none'>{sample.none}</span>
            <Button variant='outline' disabled={runner.busy} onClick={load}>{sample.load}</Button>
            <small className='load-sample-sessions__note'>{sample.note}</small>
            {runner.error && <div className='load-sample-sessions__error'><Message severity='error' text={runner.error} /></div>}
        </div>
    );
});
