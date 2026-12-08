// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, Checkbox } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { notificationsText } from '../../notificationsText';
import { type DeliveryPolicy, groupingThreshold } from './DeliveryPolicy';
import { NotificationDeliverySettingsViewModel } from './NotificationDeliverySettingsViewModel';
import { SetNotificationDeliveryPreferences } from './Preferences';
import './NotificationDeliverySettings.css';

interface NotificationDeliverySettingsProps {
    workspaceId: Guid;
    policy: DeliveryPolicy;
    readOnly?: boolean;
}

export const NotificationDeliverySettings = withViewModel<NotificationDeliverySettingsViewModel, NotificationDeliverySettingsProps>(
    NotificationDeliverySettingsViewModel, ({ viewModel, props: { workspaceId, policy, readOnly = false } }) => {
        const { delivery: text } = useTranslation(notificationsText);
        const [command] = SetNotificationDeliveryPreferences.use();
        const timesWarningId = useId();
        const daysWarningId = useId();
        const { draft, validTimes, validDays, saving, disabled, canSave } = viewModel.stateFor(policy, readOnly);

        // Arc CommandForm uses noValidate. Keep native constraint validation before submit, including Enter.
        return (
            <form className='notification-delivery-settings' onSubmit={event => {
                event.preventDefault();
                void viewModel.save(policy, workspaceId, readOnly, command);
            }}>
                <h3 className='notification-delivery-settings__title'>{text.title}</h3>
                <p className='notification-delivery-settings__secondary'>{text.description}</p>
                <Checkbox label={text.quietEnabled} checked={draft.quietEnabled} disabled={disabled}
                    onChange={quietEnabled => viewModel.change({ quietEnabled })} />
                <div className='notification-delivery-settings__times'>
                    {(['start', 'end'] as const).map(field => (
                        <label key={field} className='notification-delivery-settings__time'>
                            <span>{text[field]} <span aria-hidden='true'>*</span></span>
                            <input type='time' value={draft[field]} required disabled={disabled}
                                aria-invalid={!validTimes} aria-describedby={!validTimes ? timesWarningId : undefined}
                                onChange={event => viewModel.change({ [field]: event.currentTarget.value })} />
                        </label>
                    ))}
                </div>
                {!validTimes && <div id={timesWarningId} role='alert'><Message severity='warn' text={text.validTimes} live={false} /></div>}
                <fieldset className='notification-delivery-settings__days' disabled={disabled}
                    aria-invalid={!validDays} aria-describedby={!validDays ? daysWarningId : undefined}>
                    <legend>{text.days}</legend>
                    <div className='notification-delivery-settings__weekdays'>
                        {Object.values(text.weekdays).map((label, day) => (
                            <Checkbox key={day} label={label} disabled={disabled} checked={!!(draft.daysMask & (1 << day))}
                                onChange={() => viewModel.toggleDay(policy, day)} />
                        ))}
                    </div>
                </fieldset>
                {!validDays && <div id={daysWarningId} role='alert'><Message severity='warn' text={text.validDays} live={false} /></div>}
                <Checkbox label={fillTemplate(text.groupingEnabled, { threshold: groupingThreshold })}
                    checked={draft.groupingEnabled} disabled={disabled} onChange={groupingEnabled => viewModel.change({ groupingEnabled })} />
                {!readOnly && <div><Button type='submit' variant='outline' disabled={!canSave}>{saving ? text.saving : text.save}</Button></div>}
                {viewModel.feedback === 'saved' && <p className='notification-delivery-settings__secondary' role='status'>{text.saved}</p>}
                {viewModel.feedback === 'failed' && <Message severity='error' text={text.failed} />}
            </form>
        );
    },
);
