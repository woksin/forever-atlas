// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Link as RouterLink } from 'react-router-dom';
import { Box, Button, Paper, Typography } from '@mui/material';
import { LoadWorkshopDemoButton } from './LoadWorkshopDemoButton';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';

/** Empty state shared by Inventory, Professions and Workshop: nothing observed yet in this workspace. */
export const NoHoldingsYet = ({ what }: { what: string }) => {
    const { select } = useSelectedWorkspace();
    return (
        <Paper variant='outlined' sx={{ p: 3 }}>
            <Typography sx={{ mb: 2 }}>No characters have been observed in this workspace, so there {what} to show. Import a SavedVariables export, or load the synthetic workshop demo into its own workspace.</Typography>
            <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap', alignItems: 'flex-start' }}>
                <LoadWorkshopDemoButton onLoaded={select} />
                <Button variant='text' component={RouterLink} to='/settings'>Import SavedVariables</Button>
            </Box>
        </Paper>
    );
};
