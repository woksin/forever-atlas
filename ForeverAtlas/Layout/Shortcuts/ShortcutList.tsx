// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box, Typography } from '@mui/material';
import { layoutText } from '../layoutText';
import { useCharacterShortcuts } from './shortcutPreference';
import { useShortcutRows } from './shortcutRegistry';

export const ShortcutList = () => {
    const { shortcuts } = useTranslation(layoutText);
    const enabled = useCharacterShortcuts();
    const rows = useShortcutRows();

    return (
        <>
            <Typography variant='body2' color='text.secondary'>{enabled ? shortcuts.sequence : shortcuts.disabled}</Typography>
            <Box component='dl' sx={{ m: 0, mt: 1 }}>
                {rows.map(({ label, keys }) => (
                    <Box key={keys.join(' ')} sx={{ display: 'flex', alignItems: 'baseline', justifyContent: 'space-between', gap: 2, py: 0.5 }}>
                        <Typography component='dt' variant='body2'>{label}</Typography>
                        <Box component='dd' sx={{ m: 0, whiteSpace: 'nowrap' }}>
                            {keys.map((key, index) => (
                                <Box key={key} component='kbd' sx={{ ml: index ? 0.5 : 0, px: 0.5, border: '1px solid var(--atlas-border)', borderRadius: 1 }}>{key}</Box>
                            ))}
                        </Box>
                    </Box>
                ))}
            </Box>
        </>
    );
};

export const ShortcutDisclosure = () => {
    const { shortcuts } = useTranslation(layoutText);
    return (
        <Box component='details' sx={{ mt: 2 }}>
            <Box component='summary' sx={{ cursor: 'pointer', color: 'primary.main', mb: 1 }}>{shortcuts.title}</Box>
            <ShortcutList />
        </Box>
    );
};
