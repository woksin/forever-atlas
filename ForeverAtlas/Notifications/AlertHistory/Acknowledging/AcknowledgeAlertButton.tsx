// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { notificationsText } from '../../notificationsText';
import { AcknowledgeAlert } from './Acknowledging';
import { AcknowledgeAlertViewModel } from './AcknowledgeAlertViewModel';
import './AcknowledgeAlertButton.css';

export const AcknowledgeAlertButton = withViewModel<AcknowledgeAlertViewModel, { workspaceId: Guid; alertId: Guid; title: string }>(
    AcknowledgeAlertViewModel, ({ viewModel, props: { workspaceId, alertId, title } }) => {
    const { acknowledge: text } = useTranslation(notificationsText);
    const format = useMessageFormat();
    const [command] = AcknowledgeAlert.use();
    const { state, inactive } = viewModel;
    const acknowledge = () => viewModel.acknowledge(workspaceId, alertId, command);

    return (
        <div className='acknowledge-alert'>
            <Button type='button' variant='outline' size='small' aria-label={format.fill(text.ariaLabel, { title })} disabled={inactive} onClick={acknowledge}>
                {state === 'saving' ? text.saving : state === 'saved' ? text.saved : text.idle}
            </Button>
            <span className='acknowledge-alert-announcement' role='status'>{state === 'saved' ? text.saved : ''}</span>
            {state === 'failed' && <Message severity='error' text={text.failed} />}
        </div>
    );
});
