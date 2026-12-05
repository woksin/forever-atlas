// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box, Typography } from '@mui/material';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { settingsText } from '../settingsText';

export const BackupInstructions = () => {
    const { backups: text } = useTranslation(settingsText);
    const format = useMessageFormat();
    return (
    <>
        <Typography color='text.secondary'>{text.intro}</Typography>
        <Typography color='text.secondary'>
            {format.parts(text.configure, {
                connectorJson: <code>connector.json</code>,
                directory: <code>wtfBackup.directory</code>,
                install: <code>wtfBackup.install</code>,
                root: <code>root</code>,
                wowRoots: <code>wowRoots</code>,
                path: <code>path</code>,
                account: <code>wtfBackup.account</code>,
                accountFolder: <code>WTF/Account</code>,
            })}
        </Typography>
        <Box component='ol' sx={{ m: 0, pl: 3, display: 'grid', gap: 1.5, overflowWrap: 'anywhere' }}>
            <li>
                <Typography>{format.parts(text.backup, { flag: <code>--include-settings</code>, configCache: <code>config-cache.wtf</code>, addOns: <code>AddOns.txt</code> })}</Typography>
                <code>ForeverAtlas.Connector backup</code>
            </li>
            <li>
                <Typography>{text.verify}</Typography>
                <code>ForeverAtlas.Connector verify &lt;backup-id&gt;</code>
            </li>
            <li>
                <Typography>{format.parts(text.restore, { flag: <code>--only &lt;AddonName&gt;</code> })}</Typography>
                <code>ForeverAtlas.Connector restore &lt;backup-id&gt; --confirm --game-closed</code>
            </li>
        </Box>
        <Typography color='text.secondary'>{text.outro}</Typography>
    </>
    );
};
