// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { AtlasLink } from '../../../Design/AtlasLink';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { rosterPlanText } from '../rosterPlanText';
import type { AltRosterCoverage } from './Comparison';
import { RosterCoverageStatus } from './RosterCoverageStatus';
import './rosterPlan.css';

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
        <p className='roster-plan__text'>{rank} · {format.fill(source === 'manual' ? text.entered : text.observed, { age: age(observedAt) })}</p>
        {recipe && <p className='roster-plan__text roster-plan__text--secondary'>
            {format.fill(text.recipe, { recipe, age: age(recipeObservedAt) })}
            {recipeId != null && <> · <AtlasLink to={`/workshop?${new URLSearchParams({ workspace: String(workspaceId), recipe: String(recipeId) })}`}>
                {format.fill(text.craft, { recipe })}
            </AtlasLink></>}
        </p>}
    </>;
};

export const PlannedSkill = ({ coverage, now, workspaceId }: { coverage: SkillCoverage; now: Date; workspaceId: Guid }) => {
    const text = useTranslation(rosterPlanText);
    const format = useMessageFormat();
    const { key, evidence, status, completeListAt, alternatives } = coverage;
    return <div>
        <h5 className='roster-plan__subtitle'>{key}</h5>
        {status === RosterCoverageStatus.missing && <p className='roster-plan__text roster-plan__text--secondary'>
            {format.fill(text.missing, { age: completeListAt ? formatRelative(completeListAt, now, format.locale) : text.never })}
        </p>}
        {status === RosterCoverageStatus.untrained && <p className='roster-plan__text roster-plan__text--secondary'>{text.untrained}</p>}
        {status === RosterCoverageStatus.unknown && !evidence && <p className='roster-plan__text roster-plan__text--secondary'>{text.unknown}</p>}
        {evidence && <SkillReading evidence={evidence} now={now} workspaceId={workspaceId} />}
        {status !== RosterCoverageStatus.known && <>
            <span className='roster-plan__caption'>{alternatives.length > 0 ? text.otherAlts : text.noAlternatives}</span>
            {alternatives.length > 0 && <ul className='roster-plan__alternatives'>
                {alternatives.map(alt => <li key={String(alt.id)}>
                    <p className='roster-plan__text roster-plan__text--strong'>{alt.characterName}</p>
                    <SkillReading evidence={alt} now={now} workspaceId={workspaceId} />
                </li>)}
            </ul>}
        </>}
    </div>;
};
