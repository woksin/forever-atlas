// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { parseUtcInput } from '../../labels';
import { contentText } from '../../contentText';
import { TimelineCommandForm, TimelineCommandTextField } from '../TimelineCommandForm';
import { TimelineUtcInput, resetTimelineUtcInput } from '../TimelineUtcInput';
import { RescheduleRelease } from './Rescheduling';

const dateField = 'newEffectiveAt';

export const RescheduleReleaseForm = ({ factId, reviewer }: { factId: string; reviewer: string }) => {
    const { reschedule } = useTranslation(contentText);
    const [dateReady, setDateReady] = useState(false);

    return (
        <TimelineCommandForm<RescheduleRelease> command={RescheduleRelease} layout='row' variant='outline'
            submitLabel={reschedule.submit} failure={reschedule.failed} resetValues={{ reason: '' }}
            canSubmit={command => dateReady && !!command.reason?.trim() && !!reviewer.trim()}
            prepareValues={draft => {
                const newEffectiveAt = parseUtcInput(String(draft.get(dateField) ?? ''));
                if (!newEffectiveAt) return;
                return { factId: Guid.parse(factId), reviewer, newEffectiveAt };
            }}
            resetNativeFields={form => {
                resetTimelineUtcInput(form, dateField);
                setDateReady(false);
            }}>
            <TimelineUtcInput name={dateField} title={reschedule.newDate} required onReadyChange={setDateReady} />
            <TimelineCommandTextField<RescheduleRelease> value={command => command.reason} title={reschedule.reason} required maxLength={500} />
        </TimelineCommandForm>
    );
};
