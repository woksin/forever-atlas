// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { Message } from '@cratis/components/Display';
import type { CharacterTalents } from '../Observing/Observing';
import type { PlannedTalent, TalentBuild } from './planTypes';
import { compareTalentRanks, pointTotal, talentKey } from './talentPlanComparison';
import { RespecEstimate } from './RespecEstimate';
import { talentPlansText } from './talentPlansText';
import './talents.css';

export const useTalentLabel = () => {
    const text = useTranslation(talentPlansText);
    const format = useMessageFormat();
    return (row: PlannedTalent) => format.fill(text.rank, {
        tree: row.treeName ?? format.fill(text.tree, { index: row.treeIndex }), tier: row.tier, name: row.name,
    });
};

export const TalentPlanDiff = ({ level, snapshot, target }: { level?: number; snapshot?: CharacterTalents; target?: TalentBuild }) => {
    const text = useTranslation(talentPlansText);
    const format = useMessageFormat();
    const label = useTalentLabel();
    if (!target) return <p className='talents__text talents__text--secondary'>{text.noTarget}</p>;

    const available = level == null ? undefined : Math.max(0, level - 9);
    const targetSpent = pointTotal(target.talents);
    const remaining = available === undefined ? undefined : available - targetSpent;
    const diff = snapshot && compareTalentRanks(snapshot, target.talents);
    const tabTotals = snapshot?.tabs.map(tab => tab.pointsSpent ?? tab.talents.reduce((sum, row) => sum + row.rank, 0));
    const spent = tabTotals?.length ? tabTotals.reduce((sum, points) => sum + points, 0) : undefined;
    const observed = spent === undefined ? text.unknown : format.fill(text.atLeast, { points: spent });
    const needsReset = diff?.extra ? true : diff && !diff.uncertain ? false : undefined;

    return <div className='talents__grid'>
        <p className='talents__text'>{format.fill(text.points, { observed, target: targetSpent, available: available ?? text.unknown })}</p>
        <span className='talents__caption'>{text.pointRule}</span>
        {remaining !== undefined && (remaining < 0
            ? <div role='alert'><Message severity='warn' live={false} text={format.fill(text.over, { points: -remaining })} /></div>
            : <p className='talents__text'>{format.fill(text.remaining, { points: remaining })}</p>)}
        {diff ? <>
            {diff.uncertain && <div role='alert'><Message severity='info' live={false} text={text.uncertainRanks} /></div>}
            <p className='talents__text'>{format.fill(text.differences, { missing: diff.missing, extra: diff.extra })}</p>
            {diff.changes.length > 0 && <ul className='talents__list'>
                {diff.changes.map(({ row, targetRank }) => <li key={talentKey(row)} className='talents__text'>
                    {format.fill(text.rankDifference, { talent: label(row), observed: row.rank, target: targetRank })}
                </li>)}
            </ul>}
        </> : <p className='talents__text'>{text.noComparison}</p>}
        <RespecEstimate needsReset={needsReset} />
    </div>;
};
