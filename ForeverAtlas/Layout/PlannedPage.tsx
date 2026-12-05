// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Chip, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { layoutText } from './layoutText';
import { useNavigation } from './navigation';

export interface PlannedPageProps {
    title: string;
    milestone: string;
    description: string;
    path?: string;
}

/** Honest placeholder for a screen that is on the roadmap but not built: no numbers, no sample data. */
export const PlannedPage = ({ title, milestone, description, path }: PlannedPageProps) => {
    const { planned } = useTranslation(layoutText);
    const { plannedNavigationItems } = useNavigation();
    const item = plannedNavigationItems.find(item => item.path === path);
    const milestoneText = planned.milestone.replace('{milestone}', () => milestone);

    return (
        <Box component='section' aria-labelledby='planned-title' sx={{ maxWidth: 640 }}>
            <Typography variant='overline' color='text.secondary'>{milestoneText}</Typography>
            <Typography id='planned-title' variant='h1' component='h1' sx={{ mt: 0.5, mb: 1.5 }}>{item?.label ?? title}</Typography>
            <Typography color='text.secondary' sx={{ mb: 2 }}>{item?.description ?? description}</Typography>
            <Chip size='small' variant='outlined' label={milestoneText} />
            <Typography variant='body2' color='text.secondary' sx={{ mt: 2 }}>
                {planned.notice}
            </Typography>
        </Box>
    );
};
