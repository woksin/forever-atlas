// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { Alert, Box, Typography } from '@mui/material';
import type { CharacterTalents } from '../Observing/TalentsQuery';
import type { PlannedTalent, TalentBuild } from './planTypes';
import { compareTalentRanks, pointTotal, talentKey } from './talentPlanComparison';
import { RespecEstimate } from './RespecEstimate';
import { talentPlansText } from './talentPlansText';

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
    if (!target) return <Typography variant='body2' color='text.secondary'>{text.noTarget}</Typography>;

    const available = level == null ? undefined : Math.max(0, level - 9);
    const targetSpent = pointTotal(target.talents);
    const remaining = available === undefined ? undefined : available - targetSpent;
    const diff = snapshot && compareTalentRanks(snapshot, target.talents);
    const tabTotals = snapshot?.tabs.map(tab => tab.pointsSpent ?? tab.talents.reduce((sum, row) => sum + row.rank, 0));
    const spent = tabTotals?.length ? tabTotals.reduce((sum, points) => sum + points, 0) : undefined;
    const observed = spent === undefined ? text.unknown : format.fill(text.atLeast, { points: spent });
    const needsReset = diff?.extra ? true : diff && !diff.uncertain ? false : undefined;

    return <Box sx={{ display: 'grid', gap: 1 }}>
        <Typography variant='body2'>{format.fill(text.points, { observed, target: targetSpent, available: available ?? text.unknown })}</Typography>
        <Typography variant='caption' color='text.secondary'>{text.pointRule}</Typography>
        {remaining !== undefined && (remaining < 0
            ? <Alert severity='warning'>{format.fill(text.over, { points: -remaining })}</Alert>
            : <Typography variant='body2'>{format.fill(text.remaining, { points: remaining })}</Typography>)}
        {diff ? <>
            {diff.uncertain && <Alert severity='info'>{text.uncertainRanks}</Alert>}
            <Typography variant='body2'>{format.fill(text.differences, { missing: diff.missing, extra: diff.extra })}</Typography>
            {diff.changes.length > 0 && <Box component='ul' sx={{ m: 0, pl: 3 }}>
                {diff.changes.map(({ row, targetRank }) => <Typography key={talentKey(row)} component='li' variant='body2'>
                    {format.fill(text.rankDifference, { talent: label(row), observed: row.rank, target: targetRank })}
                </Typography>)}
            </Box>}
        </> : <Typography variant='body2'>{text.noComparison}</Typography>}
        <RespecEstimate needsReset={needsReset} />
    </Box>;
};
