// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box, Link, Stack, Typography } from '@mui/material';
import { Link as RouterLink } from 'react-router-dom';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { dataQualityPath } from '../../Settings/DataQuality/DataQualityContext';
import { dataQualityText } from '../../Settings/DataQuality/dataQualityText';
import { GoalPreset } from './GoalPreset';
import { goalPresets, presetStepPaths } from './goalPresets';
import { goalPresetText } from './goalPresetText';

export const GoalPresetSteps = ({ goal, preview = false }: { goal: GoalPreset; preview?: boolean }) => {
    const text = useTranslation(goalPresetText);
    const { title: inbox } = useTranslation(dataQualityText);
    const { fill } = useMessageFormat();

    return (
        <Box>
            <Typography component='h3' variant='subtitle2'>{fill(text.checklistTitle, { goal: text.goal[goal] })}</Typography>
            {preview && <Typography variant='body2' color='text.secondary'>{text.checklistPreview}</Typography>}
            <Stack component='ol' gap={0.5} sx={{ my: 0.5, pl: 3 }}>
                {goalPresets[goal].steps.map(key => {
                    const step = text.steps[key];
                    return <Typography component='li' variant='body2' key={key}>
                        {step.detail}{!preview && <> <Link component={RouterLink} to={presetStepPaths[key]}>{'action' in step ? step.action : text.importAtlas}</Link></>}
                    </Typography>;
                })}
                <Typography component='li' variant='body2'>
                    {text.quality}{!preview && <> <Link component={RouterLink} to={dataQualityPath}>{inbox}</Link></>}
                </Typography>
            </Stack>
        </Box>
    );
};
