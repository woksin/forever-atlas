// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Link } from '@mui/material';
import { Link as RouterLink } from 'react-router-dom';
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
    return <Alert severity='info'>
        {format.fill(text.hint, { count })}{' '}
        <Link component={RouterLink} to={`/workshop?workspace=${workspaceId}`}>{text.open}</Link>
    </Alert>;
};
