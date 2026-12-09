// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { labelOf, todayText } from '../../Today/todayText';
import { goalPresetText } from './goalPresetText';
import './GoalPresetCopy.css';

interface GoalPresetChangesProps {
    workspace: string;
    current: { objective: string; preferredKinds: readonly string[] };
    proposed: { objective: string; preferredKinds: readonly string[] };
}

export const GoalPresetChanges = ({ workspace, current, proposed }: GoalPresetChangesProps) => {
    const text = useTranslation(goalPresetText);
    const labels = useTranslation(todayText);
    const format = useMessageFormat();
    const objective = (token: string) => labelOf(labels.objective, token);
    const preferred = (kinds: readonly string[]) => kinds.length
        ? [...kinds].sort().map(kind => labelOf(labels.kind, kind)).join(', ')
        : text.none;
    const line = (setting: string, before: string, after: string) => before === after
        ? format.fill(text.unchangedLine, { setting, value: before })
        : format.fill(text.changeLine, { setting, before, after });

    return (
        <div className='goal-preset-copy goal-preset-changes' aria-live='polite'>
            <h3>{format.fill(text.workspace, { workspace })}</h3>
            <p>{line(text.objective, objective(current.objective), objective(proposed.objective))}</p>
            <p>{line(text.preferred, preferred(current.preferredKinds), preferred(proposed.preferredKinds))}</p>
            <p className='goal-preset-copy__secondary'>{text.kept}</p>
        </div>
    );
};
