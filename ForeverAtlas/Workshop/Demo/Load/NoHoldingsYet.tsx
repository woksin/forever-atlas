// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Link as RouterLink } from 'react-router-dom';
import { Box, Button, Paper, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workshopText } from '../../workshopText';
import { LoadWorkshopDemoButton } from './LoadWorkshopDemoButton';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { stackedFormSx } from '../../../Design/responsive';

/** Empty state shared by Inventory, Professions and Workshop: nothing observed yet in this workspace. */
export const NoHoldingsYet = ({ what }: { what: string }) => {
    const { select } = useSelectedWorkspace();
    const { demo: text } = useTranslation(workshopText);
    const format = useMessageFormat();
    const reasons: Record<string, string> = {
        'is nothing to compare against owned stock': text.whatNothingToCompare,
        'are no professions': text.whatNoProfessions,
        'are no holdings': text.whatNoHoldings,
    };
    return (
        <Paper variant='outlined' sx={{ p: 3 }}>
            <Typography sx={{ mb: 2 }}>{format.fill(text.noHoldings, { what: reasons[what] ?? what })}</Typography>
            <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap', alignItems: 'flex-start', ...stackedFormSx }}>
                <LoadWorkshopDemoButton onLoaded={select} />
                <Button variant='text' component={RouterLink} to='/settings'>{text.import}</Button>
            </Box>
        </Paper>
    );
};
