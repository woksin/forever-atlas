// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { contentText } from '../../contentText';
import { TimelineCommandForm, TimelineCommandTextField } from '../TimelineCommandForm';
import { CancelRelease } from './Cancellation';

export const CancelReleaseButton = ({ factId, reviewer }: { factId: string; reviewer: string }) => {
    const { cancel } = useTranslation(contentText);

    return (
        <TimelineCommandForm<CancelRelease> command={CancelRelease} layout='row' variant='outline' tone='critical'
            submitLabel={cancel.submit} failure={cancel.failed} resetValues={{ reason: '' }}
            canSubmit={command => !!command.reason?.trim() && !!reviewer.trim()}
            prepareValues={() => ({ factId: Guid.parse(factId), reviewer })}>
            <TimelineCommandTextField<CancelRelease> value={command => command.reason} title={cancel.reason} required maxLength={500} />
        </TimelineCommandForm>
    );
};
