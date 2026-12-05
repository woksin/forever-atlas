// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Alert, Link } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { Link as RouterLink } from 'react-router-dom';
import { RestockInWorkspace } from './Shortfall';
import { inventoryText } from '../../inventoryText';
import { useMessageFormat } from '../../../Localization/useMessageFormat';

/**
 * Optional Today hint: shown only while a character with restock targets has a known shortfall. It names a raid only
 * when an upcoming raid plan lists that character; unknown shortfalls are never counted as short.
 */
export const RestockTodaySignal = ({ workspaceId }: { workspaceId: Guid }) => {
    const { restockSignal: text } = useTranslation(inventoryText);
    const format = useMessageFormat();
    const [result] = RestockInWorkspace.use({ workspaceId });
    const short = (result.data[0]?.characters ?? []).filter(character => character.shortCount > 0);
    if (short.length === 0) return null;
    const raiding = short.filter(character => character.nextRaidAt)
        .sort((a, b) => new Date(a.nextRaidAt!).getTime() - new Date(b.nextRaidAt!).getTime());
    const next = raiding[0];
    const names = (next ? raiding : short).map(character => character.characterName).join(', ');
    return (
        <Alert severity={next ? 'warning' : 'info'}>
            {next
                ? format.fill(text.beforeRaid, { names, raid: next.nextRaidName ?? text.raidFallback, time: format.dateTime(next.nextRaidAt!) })
                : format.fill(text.below, { names })}{' '}
            <Link component={RouterLink} to={`/inventory?workspace=${workspaceId}`}>{text.open}</Link>
        </Alert>
    );
};
