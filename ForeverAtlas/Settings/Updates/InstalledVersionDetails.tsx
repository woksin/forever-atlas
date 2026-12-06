// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Box, Typography } from '@mui/material';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { AddonCompatibilityForWorkspace } from '../Addons/Report/Report';
import { CurrentVersions } from './Versions/Versions';
import { updatesText } from './updatesText';

export const InstalledVersionDetails = ({ workspaceId }: { workspaceId?: string }) => {
    const text = useTranslation(updatesText);
    const format = useMessageFormat();
    const [local] = CurrentVersions.use();
    const [inventory] = AddonCompatibilityForWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    const report = inventory.data.find(item => item.id.toString() === workspaceId);
    const addonVersion = report?.addons.find(addon => addon.folder.toLowerCase() === 'foreveratlas')?.version;
    const versions = local.isSuccess && local.hasData ? local.data : undefined;

    return <Box component='dl' sx={{ m: 0, '& > dd': { m: 0, mb: 1 } }}>
        <Typography component='dt'>{text.app}</Typography>
        <Typography component='dd' color='text.secondary'>{versions?.app || text.unknown}</Typography>
        <Typography component='dt'>{text.addon}</Typography>
        <Box component='dd'>
            <Typography color='text.secondary'>{addonVersion || text.unknown}</Typography>
            <Typography variant='body2' color='text.secondary'>{report && addonVersion
                ? format.fill(text.addonScanned, { time: format.instant(report.scannedAt) }) : text.addonUnknown}</Typography>
        </Box>
        <Typography component='dt'>{text.schema}</Typography>
        <Typography component='dd' color='text.secondary'>{versions ? format.number(versions.schema) : text.unknown}</Typography>
    </Box>;
};
