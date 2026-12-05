// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Link } from '@mui/material';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Link as RouterLink } from 'react-router-dom';
import { DropAttemptsInWorkspace } from './Tracking';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText } from '../../farmingText';
import { formatChance } from './dropAttemptText';

/** Optional Today hint: shown only while the player has open drop targets. It suggests nothing Atlas cannot observe. */
export const DropAttemptsTodaySignal = ({ workspaceId }: { workspaceId: Guid }) => {
    const [result] = DropAttemptsInWorkspace.use({ workspaceId });
    const { dropSignal } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;
    const open = (result.data[0]?.targets ?? []).filter(target => !target.obtained);
    if (open.length === 0) return null;
    const longest = open.reduce((most, target) => target.attempts > most.attempts ? target : most);
    return (
        <Alert severity='info'>
            {fillTemplate(dropSignal.hunting, {
                count: open.length,
                drops: open.length === 1 ? dropSignal.drop : dropSignal.drops,
                name: longest.name,
                attempts: longest.attempts.toLocaleString(locale),
                attemptWord: longest.attempts === 1 ? dropSignal.attempt : dropSignal.attempts,
            })}
            {longest.chanceSeenByNow != null && fillTemplate(dropSignal.chance, { chance: formatChance(longest.chanceSeenByNow, locale) })}.{' '}
            <Link component={RouterLink} to={`/farming/drop-attempts?workspace=${workspaceId}`}>{dropSignal.open}</Link>
        </Alert>
    );
};
