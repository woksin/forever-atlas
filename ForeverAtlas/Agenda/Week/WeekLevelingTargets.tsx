// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext, type CSSProperties } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { AccessibilityContext } from '../../Design/AccessibilityContext';
import { QueryState } from '../../Design/QueryState';
import { LevelingTargetSummary } from '../../Progression/Leveling/Targets/LevelingTargetSummary';
import { levelingTargetText } from '../../Progression/Leveling/Targets/levelingTargetText';
import { useTargetOutlooks } from '../../Progression/Leveling/Targets/useTargetOutlooks';
import { DemoChip } from '../../Progression/progressionShared';
import { PlayWindowsInWorkspace } from '../PlayWindows/Setting/Setting';
import './WeekLevelingTargets.css';

interface Props {
    workspaceId: Guid;
    characterId?: string;
    now: Date;
    zone?: string;
}

export const WeekLevelingTargets = ({ workspaceId, characterId, now, zone }: Props) => {
    const text = useTranslation(levelingTargetText);
    const textScale = useContext(AccessibilityContext)?.resolved.textScale ?? 1;
    const result = useTargetOutlooks(workspaceId);
    const [availability] = PlayWindowsInWorkspace.use({ workspaceId });
    const pending = result.isPerforming || !result.isReady;
    const rows = result.data.filter(row => !characterId || row.target.characterId.toString() === characterId);
    const windows = availability.isReady && availability.isSuccess && availability.isAuthorized && !availability.isPerforming
        ? availability.data.find(row => row.id.toString() === workspaceId.toString())?.windows ?? [] : undefined;
    if (!zone || (!pending && result.isAuthorized && result.isSuccess && rows.length === 0)) return null;

    const clock = { now, zone, windows };
    const style: CSSProperties & { '--week-leveling-targets-text-scale': number } = { '--week-leveling-targets-text-scale': textScale };
    return <Surface as='section' aria-label={text.title} className='week-leveling-targets' style={style}>
        <h3 className='week-leveling-targets__title'>{text.title}</h3>
        <QueryState isReady={result.isReady} isPerforming={pending} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
            <ul className='week-leveling-targets__list' role='list'>
                {rows.map(row => <li key={row.target.characterId.toString()}>
                    <div className='week-leveling-targets__character'>
                        <h4 className='week-leveling-targets__name'>{String(row.character.name)}</h4>
                        <DemoChip isDemo={row.character.isDemo} />
                    </div>
                    <LevelingTargetSummary target={row} clock={clock} />
                </li>)}
            </ul>
            {rows.length > 0 && <p className='week-leveling-targets__note'>{text.capacityNote}</p>}
        </QueryState>
    </Surface>;
};
