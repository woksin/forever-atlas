// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Message } from '@cratis/components/Display';
import { AtlasLink } from '../../../Design/AtlasLink';
import { useNow } from '../../../Agenda/useNow';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { IdleCooldownHintForWorkspace } from './Idle';
import { idleCooldownText } from './idleCooldownText';

export const IdleCooldownTodayHint = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(idleCooldownText);
    const format = useMessageFormat();
    const now = useNow(60_000);
    const [result, refresh] = IdleCooldownHintForWorkspace.use({ workspaceId });
    useRefreshOn(String(now.getTime()), () => { refresh({ workspaceId }); });
    const count = result.hasData && result.isSuccess ? result.data?.idleCount ?? 0 : 0;
    if (count === 0) return null;
    return <div role='alert'>
        <Message severity='info' live={false}>
            {format.fill(text.hint, { count })}{' '}
            <AtlasLink to={`/workshop?workspace=${workspaceId}`}>{text.open}</AtlasLink>
        </Message>
    </div>;
};
