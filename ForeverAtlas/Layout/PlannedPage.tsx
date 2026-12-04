// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Chip, Typography } from '@mui/material';

export interface PlannedPageProps {
    title: string;
    milestone: string;
    description: string;
}

/** Honest placeholder for a screen that is on the roadmap but not built: no numbers, no sample data. */
export const PlannedPage = ({ title, milestone, description }: PlannedPageProps) => (
    <Box component='section' aria-labelledby='planned-title' sx={{ maxWidth: 640 }}>
        <Typography variant='overline' color='text.secondary'>Planned — milestone {milestone}</Typography>
        <Typography id='planned-title' variant='h1' component='h1' sx={{ mt: 0.5, mb: 1.5 }}>{title}</Typography>
        <Typography color='text.secondary' sx={{ mb: 2 }}>{description}</Typography>
        <Chip size='small' variant='outlined' label={`Planned — milestone ${milestone}`} />
        <Typography variant='body2' color='text.secondary' sx={{ mt: 2 }}>
            This screen is not built yet. Nothing here is real data.
        </Typography>
    </Box>
);
