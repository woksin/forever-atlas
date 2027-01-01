// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { ProgressBar, Tag, type TagSeverity } from '@cratis/components/Display';
import { designText } from '../../Design/designText';
import { FoldedSection } from '../../Design/FoldedSection';
import { formatRelative } from '../../Design/format';
import { FarmTimeCostLabel } from '../../Farming/Routes/Ranking/FarmTimeCostLabel';
import type { CharacterNames } from '../../Farming/useCharacterNames';
import { formatInstant, formatOptionalCopper, formatRate, formatSignedCopper } from '../../Farming/money';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { goalsText } from '../goalsText';
import { GoldFeasibilityNote } from './Feasibility/GoldFeasibility';
import type { GoldGoalFeasibility } from './Feasibility/Feasibility';
import { GoldGoalStatus } from './GoldGoalStatus';
import type { GoldGoalProgress } from './Progress/Progress';

const statusKeys: Record<GoldGoalStatus, 'unknown' | 'reached' | 'overdue' | 'noPace' | 'onTrack' | 'behind' | 'projected'> = {
    [GoldGoalStatus.unknown]: 'unknown',
    [GoldGoalStatus.reached]: 'reached',
    [GoldGoalStatus.overdue]: 'overdue',
    [GoldGoalStatus.noPace]: 'noPace',
    [GoldGoalStatus.onTrack]: 'onTrack',
    [GoldGoalStatus.behind]: 'behind',
    [GoldGoalStatus.projected]: 'projected',
};

const statusSeverities: Record<GoldGoalStatus, TagSeverity> = {
    [GoldGoalStatus.unknown]: 'secondary',
    [GoldGoalStatus.reached]: 'success',
    [GoldGoalStatus.overdue]: 'danger',
    [GoldGoalStatus.noPace]: 'secondary',
    [GoldGoalStatus.onTrack]: 'success',
    [GoldGoalStatus.behind]: 'warn',
    [GoldGoalStatus.projected]: 'info',
};

const MeasuredFarmPace = ({ farmEstimate, paceWindowDays }: Pick<GoldGoalProgress, 'farmEstimate' | 'paceWindowDays'>) => {
    const { gold: text } = useTranslation(goalsText);
    const format = useMessageFormat();
    const rate = farmEstimate
        ? format.fill(farmEstimate.sessionCount === 1 ? text.farmMeasuredOne : text.farmMeasuredMany, { rate: formatRate(farmEstimate.medianRealizedCopperPerHour, undefined, format.locale), count: farmEstimate.sessionCount })
        : text.farmUnknown;
    const hours = farmEstimate?.activeHoursToTarget;
    return (
        <p className='goals-body2'>
            {format.fill(text.farmPace, { rate, days: paceWindowDays })}
            {hours != null && format.fill(text.farmHours, { hours: format.number(hours) })}
        </p>
    );
};

export const GoldGoalRow = ({ goal, farmTime, feasibility, characters, busy, onEdit, onClose, choice, onChoose }: {
    choice: boolean | undefined; onChoose: (open: boolean) => void;
    goal: GoldGoalProgress; farmTime?: string; feasibility?: GoldGoalFeasibility; characters: CharacterNames; busy: boolean; onEdit: () => void; onClose: () => void;
}) => {
    const { gold: text, status } = useTranslation(goalsText);
    const { evidence } = useTranslation(designText);
    const format = useMessageFormat();
    const locale = format.locale;
    const observed = goal.observedCopper;
    const percent = observed === undefined || observed === null ? undefined : Math.min(100, Math.floor((observed / goal.targetCopper) * 100));
    const scope = goal.characterId ? characters.nameOf(goal.characterId) : text.allCharacters;
    return (
        <li className='goals-card'>
            <div className='goals-row'>
                <h3 className='goals-h3'>{goal.name}</h3>
                <Tag severity={statusSeverities[goal.status]} value={status[statusKeys[goal.status]] ?? ''} />
                <span className='goals-body goals-secondary'>{scope}</span>
            </div>
            <p className='goals-body'>
                {format.fill(text.observedOfTarget, { observed: formatOptionalCopper(observed, evidence.unknown, locale), target: formatSignedCopper(goal.targetCopper, false, locale) })}
                {percent !== undefined && format.fill(text.percentSuffix, { percent })}
                {goal.remainingCopper !== undefined && goal.remainingCopper !== null && goal.remainingCopper > 0 && format.fill(text.toGo, { amount: formatSignedCopper(goal.remainingCopper, false, locale) })}
            </p>
            <FarmTimeCostLabel className='goals-body2' label={farmTime} />
            {percent !== undefined && <ProgressBar className='goals-progress' mode='determinate' showValue={false} value={percent} aria-label={format.fill(text.progressLabel, { name: goal.name, percent })} />}
            {goal.characterMissing && <span className='goals-caption goals-secondary'>{text.characterMissing}</span>}
            <p className='goals-body2'>
                {goal.paceCopperPerDay === undefined || goal.paceCopperPerDay === null
                    ? format.fill(text.paceUnknown, { days: goal.paceWindowDays })
                    : format.fill(goal.paceCashFlows === 1 ? text.paceKnownOne : text.paceKnownMany, { pace: formatSignedCopper(goal.paceCopperPerDay, true, locale), flows: goal.paceCashFlows, days: goal.paceWindowDays })}
                {goal.projectedAt && format.fill(text.projectedAt, { when: formatInstant(goal.projectedAt, undefined, locale) })}
            </p>
            <FoldedSection title={text.calculation} level='h3' choice={choice} onChoose={onChoose}
                className='gold-goal-calculation' titleClassName='gold-goal-calculation__title'>
                {goal.unobservedCharacters > 0 && !goal.characterMissing && (
                    <span className='goals-caption goals-secondary'>
                        {format.fill(goal.unobservedCharacters === 1 ? text.unobservedOne : text.unobservedMany, { count: goal.unobservedCharacters })}
                    </span>
                )}
                {goal.oldestGoldObservedAt && <span className='goals-caption goals-secondary'>{format.fill(text.oldestObservation, { when: formatRelative(goal.oldestGoldObservedAt, undefined, locale) })}</span>}
                <MeasuredFarmPace farmEstimate={goal.farmEstimate} paceWindowDays={goal.paceWindowDays} />
                {goal.deadline && (
                    <p className='goals-body2'>
                        {format.fill(text.deadline, { when: formatInstant(goal.deadline, undefined, locale) })}
                        {goal.requiredCopperPerDay !== undefined && goal.requiredCopperPerDay !== null && format.fill(text.needsPerDay, { amount: formatSignedCopper(goal.requiredCopperPerDay, false, locale) })}
                        {goal.requiredCopperPerHour !== undefined && goal.requiredCopperPerHour !== null && format.fill(text.needsPerHour, { rate: formatRate(goal.requiredCopperPerHour, undefined, locale), minutes: goal.dailyMinutes ?? '' })}
                    </p>
                )}
                {feasibility && <GoldFeasibilityNote feasibility={feasibility} />}
            </FoldedSection>
            <div className='goals-actions'>
                <Button type='button' variant='ghost' size='small' disabled={busy} onClick={onEdit} aria-label={format.fill(text.editLabel, { name: goal.name })}>{text.edit}</Button>
                <Button type='button' variant='ghost' size='small' disabled={busy} onClick={onClose} aria-label={format.fill(text.stopLabel, { name: goal.name })}>{text.stopTracking}</Button>
            </div>
        </li>
    );
};
