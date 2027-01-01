// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { NumberInput } from '@cratis/components/Common';
import { QueryState } from '../../../Design/QueryState';
import { chartText } from '../../../Design/chartText';
import { recentStepSamples } from '../../../Design/stepLinePath';
import { StepLineChart } from '../../../Design/StepLineChart';
import { progressChartText } from '../../Charts/progressChartText';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { DemoChip, Panel } from '../../progressionShared';
import { LevelPaceRange } from '../LevelPaceRange';
import { LevelingEtaForCharacter, type LevelingEta } from './Eta';
import { levelingEtaText } from './levelingEtaText';
import { ActivityPace } from './ActivityPace';

const Estimate = ({ eta }: { eta: LevelingEta }) => {
    const text = useTranslation(levelingEtaText);
    const { fill } = useMessageFormat();
    const [entered, setEntered] = useState<number | null>(null);
    const targetId = useId();
    const { level, levelCap } = eta;
    if (level == null) return <p className='progression-text progression-muted'>{text.noLevel}</p>;
    if (levelCap != null && level >= levelCap) return <p className='progression-text'>{fill(text.capReached, { level: levelCap })}</p>;

    const target = levelCap ?? (entered === null ? level + 1 : entered);
    const valid = Number.isSafeInteger(target) && target > level;
    return (
        <>
            {levelCap != null ? (
                <p className='progression-text progression-text--small progression-muted'>{fill(text.cap, { level: levelCap })}</p>
            ) : (
                <div className='progression-field progression-field--inline'>
                    <label htmlFor={targetId}>{text.target}</label>
                    <NumberInput id={targetId} value={entered} onChange={setEntered} maximumFractionDigits={20} useGrouping={false}
                        invalid={!valid} description={valid ? text.defaultTarget : undefined} errorMessage={fill(text.invalidTarget, { level })} />
                </div>
            )}
            {valid && (
                <>
                    <p className='progression-text'>{fill(text.estimate, { current: level, target })}</p>
                    <LevelPaceRange label={text.played} sample={text.playedSample} pace={eta.playedTime} levels={target - level} />
                    <LevelPaceRange label={text.calendar} sample={text.calendarSample} pace={eta.calendarTime} levels={target - level} />
                    <span className='progression-caption'>{text.method}</span>
                </>
            )}
        </>
    );
};

/** The character's estimated played and elapsed calendar time to the target level. */
export const LevelingEtaPanel = ({ workspaceId, characterId, showHistory }: { workspaceId: Guid; characterId: Guid; showHistory?: boolean }) => {
    const text = useTranslation(levelingEtaText);
    const [result] = LevelingEtaForCharacter.use({ workspaceId, characterId });
    const eta = result.data[0];
    const chart = useTranslation(progressChartText);

    const { noData } = useTranslation(chartText);
    const samples = eta?.levelHistory.map(({ at, value }) => ({ at: at.getTime(), value })) ?? [];
    const hasHistory = recentStepSamples(samples).some(sample => sample.value != null);

    return (
        <Panel title={text.title} action={<DemoChip isDemo={eta?.isDemo} />}>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!eta} emptyMessage={text.noCharacter}>
                {eta && <>
                    <Estimate eta={eta} />
                    <ActivityPace eta={eta} />
                    {showHistory && (hasHistory ? <>
                        <h3 className='progression-subheading'>{chart.levelTitle}</h3>
                        <StepLineChart label={chart.levelTitle} valueLabel={chart.level}
                            samples={samples} />
                    </> : <p className='progression-text progression-muted'><strong>{chart.levelTitle}:</strong> {noData}</p>)}
                </>}
            </QueryState>
        </Panel>
    );
};
