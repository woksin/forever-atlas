// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box, Button, Typography } from '@mui/material';
import { Link as RouterLink, useNavigate } from 'react-router-dom';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { tourStartParameter } from './tourState';
import { tourText } from './tourText';

/** Settings content for replaying the tour and opening the glossary. */
export const TourSettings = () => {
    const { settings } = useTranslation(tourText);
    const { selected } = useSelectedWorkspace();
    const navigate = useNavigate();
    const isDemo = selected?.isDemo === true;
    return (
        <>
            <Typography color='text.secondary'>{settings.intro}</Typography>
            {!isDemo && <Typography color='text.secondary'>{settings.needsDemo}</Typography>}
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
                <Button variant='outlined' disabled={!isDemo} onClick={() => navigate(`/today?${tourStartParameter}=1`)}>{settings.replay}</Button>
                <Button variant='outlined' component={RouterLink} to='/glossary'>{settings.openGlossary}</Button>
            </Box>
        </>
    );
};
