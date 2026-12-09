// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Link as RouterLink } from 'react-router-dom';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { dataQualityPath } from '../../Settings/DataQuality/DataQualityContext';
import { dataQualityText } from '../../Settings/DataQuality/dataQualityText';
import { GoalPreset } from './GoalPreset';
import { goalPresets, presetStepPaths } from './goalPresets';
import { goalPresetText } from './goalPresetText';
import './GoalPresetCopy.css';

export const GoalPresetSteps = ({ goal, preview = false }: { goal: GoalPreset; preview?: boolean }) => {
    const text = useTranslation(goalPresetText);
    const { title: inbox } = useTranslation(dataQualityText);
    const { fill } = useMessageFormat();

    return (
        <div className='goal-preset-copy'>
            <h3>{fill(text.checklistTitle, { goal: text.goal[goal] })}</h3>
            {preview && <p className='goal-preset-copy__secondary'>{text.checklistPreview}</p>}
            <ol>
                {goalPresets[goal].steps.map(key => {
                    const step = text.steps[key];
                    return <li key={key}>
                        {step.detail}{!preview && <> <RouterLink to={presetStepPaths[key]}>{'action' in step ? step.action : text.importAtlas}</RouterLink></>}
                    </li>;
                })}
                <li>
                    {text.quality}{!preview && <> <RouterLink to={dataQualityPath}>{inbox}</RouterLink></>}
                </li>
            </ol>
        </div>
    );
};
