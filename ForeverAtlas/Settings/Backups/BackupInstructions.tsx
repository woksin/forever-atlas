// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Typography } from '@mui/material';

export const BackupInstructions = () => (
    <>
        <Typography color='text.secondary'>Back up addon settings on this computer with the local Connector. No app pairing is needed.</Typography>
        <Typography color='text.secondary'>In <code>connector.json</code>, set <code>wtfBackup.directory</code> to the absolute path of an existing private folder outside WoW. In <code>wtfBackup.install</code>, set <code>root</code> to the zero-based index in <code>wowRoots</code> and <code>path</code> to the install path relative to that root (empty if it already contains WTF). Set <code>wtfBackup.account</code> to the exact folder name under <code>WTF/Account</code>.</Typography>
        <Box component='ol' sx={{ m: 0, pl: 3, display: 'grid', gap: 1.5, overflowWrap: 'anywhere' }}>
            <li>
                <Typography>Exit WoW to flush addon settings, then make a backup. Add <code>--include-settings</code> to also copy <code>config-cache.wtf</code> and <code>AddOns.txt</code>.</Typography>
                <code>ForeverAtlas.Connector backup</code>
            </li>
            <li>
                <Typography>Use the backup ID printed by the Connector to check the copy.</Typography>
                <code>ForeverAtlas.Connector verify &lt;backup-id&gt;</code>
            </li>
            <li>
                <Typography>Keep WoW fully closed and stop Connector sync. Restore overwrites matching files only after saving a safety backup. To restore just one addon's SavedVariables, append <code>--only &lt;AddonName&gt;</code>.</Typography>
                <code>ForeverAtlas.Connector restore &lt;backup-id&gt; --confirm --game-closed</code>
            </li>
        </Box>
        <Typography color='text.secondary'>Backups stay in the directory you configure. This page cannot read or restore them.</Typography>
    </>
);
