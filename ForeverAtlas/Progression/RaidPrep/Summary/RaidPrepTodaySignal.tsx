// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Message } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { useNow } from '../../../Agenda/useNow';
import { AtlasLink } from '../../../Design/AtlasLink';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { raidPrepText } from '../raidPrepText';
import { useLinkedRaidPrep } from './useLinkedRaidPrep';

export const RaidPrepTodaySignal = ({ workspaceId }: { workspaceId: Guid }) => {
    const { signal: text } = useTranslation(raidPrepText);
    const plans = useLinkedRaidPrep(workspaceId);
    const now = useNow();
    const pending = plans.filter(plan => plan.readyCount < plan.totalCount && new Date(plan.plannedAt) >= now).length;
    if (pending === 0) return null;
    return (
        <div role='alert'>
            <Message severity='warn' live={false}>
                {fillTemplate(pending === 1 ? text.incompleteOne : text.incompleteMany, { count: pending })}{' '}
                <AtlasLink to={`/raid-prep?workspace=${workspaceId}`}>{text.review}</AtlasLink>
            </Message>
        </div>
    );
};
