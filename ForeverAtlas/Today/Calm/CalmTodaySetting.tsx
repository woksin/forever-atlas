// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Switch } from '@cratis/components/Common';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { calmNotificationCap, maxCalmLimit, minCalmLimit } from './calmToday';
import { setCalmEnabled, setCalmLimit, useCalmPreference } from './calmTodayPreferences';
import { calmText } from './calmText';

export const CalmTodaySetting = () => {
    const text = useTranslation(calmText);
    const format = useMessageFormat();
    const { enabled, limit } = useCalmPreference();
    const helpId = useId();
    const limitId = useId();
    return (
        <div>
            <Switch label={text.setting} aria-describedby={helpId} checked={enabled} onChange={setCalmEnabled} />
            <p id={helpId} className='settings-page__text settings-page__text--secondary'>{format.fill(text.settingHelp, { cap: calmNotificationCap })}</p>
            {enabled && (
                <label htmlFor={limitId}>{text.limit}{' '}
                    <input id={limitId} type='number' min={minCalmLimit} max={maxCalmLimit} value={limit}
                        onChange={event => setCalmLimit(event.currentTarget.valueAsNumber)} />
                </label>
            )}
        </div>
    );
};
