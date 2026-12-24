// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { PlansWaitingOnAlts } from './WaitingPlans';
import { AtlasLink } from '../../../Design/AtlasLink';
import { formatRelative } from '../../../Design/format';
import { inventoryText } from '../../inventoryText';
import { useMessageFormat } from '../../../Localization/useMessageFormat';

/** Optional Today hint: shown only while a saved production plan has open transfer steps whose materials are still observed on another character. */
export const MailRoutingTodaySignal = ({ workspaceId }: { workspaceId: Guid }) => {
    const { mailSignal: text } = useTranslation(inventoryText);
    const format = useMessageFormat();
    const [result] = PlansWaitingOnAlts.use({ workspaceId });
    const waiting = result.data;
    if (waiting.length === 0) return null;
    const first = waiting[0];
    const holders = [...new Set(first.materials.map(material => material.fromName))];
    const receivers = [...new Set(first.materials.map(material => material.toName))];
    return (
        <div role='alert'>
            <Message severity='info' live={false} text={<>
            {format.fill(text.waiting, {
                plan: first.planName,
                materials: format.fill(first.materials.length === 1 ? text.materialsOne : text.materialsOther, { count: first.materials.length }),
                holders: holders.join(', '),
                receivers: receivers.join(', '),
                planned: formatRelative(first.snapshotAt, undefined, format.locale),
            })}
            {waiting.length > 1 && format.fill(waiting.length === 2 ? text.moreOne : text.moreOther, { count: waiting.length - 1 })}{' '}
            <AtlasLink to={`/workshop/plans/${first.planId}?workspace=${workspaceId}`}>{text.openPlan}</AtlasLink>
            {' · '}
            <AtlasLink to={`/inventory?workspace=${workspaceId}&tab=routing`}>{text.inventory}</AtlasLink>
            </>} />
        </div>
    );
};
