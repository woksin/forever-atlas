// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Box, Link, Stack, Typography } from '@mui/material';
import { Link as RouterLink } from 'react-router-dom';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { rosterPlanText } from '../rosterPlanText';
import { RosterCoverageStatus, type AltRosterCoverage } from './Comparison';

type SkillEvidence = AltRosterCoverage['currentSkills'][number];
type SkillCoverage = AltRosterCoverage['skills'][number];

export const SkillReading = ({ evidence, now, workspaceId }: { evidence: SkillEvidence; now: Date; workspaceId: Guid }) => {
    const text = useTranslation(rosterPlanText);
    const format = useMessageFormat();
    const age = (date?: Date | string | null) => date ? formatRelative(date, now, format.locale) : text.never;
    const { skill, cap, source, observedAt, recipe, recipeId, recipeObservedAt } = evidence;
    const rank = skill == null
        ? cap == null ? text.unknown : format.fill(text.capOnly, { cap })
        : cap == null ? format.fill(text.rankWithoutCap, { rank: skill }) : format.fill(text.rankWithCap, { rank: skill, cap });
    return <>
        <Typography variant='body2'>{rank} · {format.fill(source === 'manual' ? text.entered : text.observed, { age: age(observedAt) })}</Typography>
        {recipe && <Typography variant='body2' color='text.secondary'>
            {format.fill(text.recipe, { recipe, age: age(recipeObservedAt) })}
            {recipeId != null && <> · <Link component={RouterLink} to={`/workshop?${new URLSearchParams({ workspace: String(workspaceId), recipe: String(recipeId) })}`}>
                {format.fill(text.craft, { recipe })}
            </Link></>}
        </Typography>}
    </>;
};

export const PlannedSkill = ({ coverage, now, workspaceId }: { coverage: SkillCoverage; now: Date; workspaceId: Guid }) => {
    const text = useTranslation(rosterPlanText);
    const format = useMessageFormat();
    const { key, evidence, status, completeListAt, alternatives } = coverage;
    return <Box>
        <Typography component='h5' variant='subtitle2'>{key}</Typography>
        {status === RosterCoverageStatus.missing && <Typography variant='body2' color='text.secondary'>
            {format.fill(text.missing, { age: completeListAt ? formatRelative(completeListAt, now, format.locale) : text.never })}
        </Typography>}
        {status === RosterCoverageStatus.untrained && <Typography variant='body2' color='text.secondary'>{text.untrained}</Typography>}
        {status === RosterCoverageStatus.unknown && !evidence && <Typography variant='body2' color='text.secondary'>{text.unknown}</Typography>}
        {evidence && <SkillReading evidence={evidence} now={now} workspaceId={workspaceId} />}
        {status !== RosterCoverageStatus.known && <>
            <Typography variant='caption' color='text.secondary'>{alternatives.length > 0 ? text.otherAlts : text.noAlternatives}</Typography>
            {alternatives.length > 0 && <Stack component='ul' spacing={1} sx={{ my: 0 }}>
                {alternatives.map(alt => <Box key={String(alt.id)} component='li'>
                    <Typography variant='body2' sx={{ fontWeight: 600 }}>{alt.characterName}</Typography>
                    <SkillReading evidence={alt} now={now} workspaceId={workspaceId} />
                </Box>)}
            </Stack>}
        </>}
    </Box>;
};
