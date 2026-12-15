// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, NumberInput } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { AtlasLinkButton } from '../../../Design/AtlasLink';
import { HeadlineCard } from '../../../Design/HeadlineCard';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { CheckRaidPrepAssignment, type PlanCheckProblem, type RaidPrepPlanCheck } from './PlanChecking';
import { PlanCheckKind } from './PlanCheckKind';
import { PlanCheckReason } from './PlanCheckReason';
import { PlanCheckActionCode } from './PlanCheckActionCode';
import { planCheckText } from './planCheckText';

const maximumRuns = 999;

type Text = ReturnType<typeof planCheckText.forLocale>;

const reasonLabels = (text: Text) => ({
    [PlanCheckReason.itemNotObserved]: text.itemNotObserved,
    [PlanCheckReason.stockNotConfirmed]: text.stockNotConfirmed,
    [PlanCheckReason.slotNotObserved]: text.slotNotObserved,
    [PlanCheckReason.classNotObserved]: text.classNotObserved,
    [PlanCheckReason.classEligibilityUnavailable]: text.classEligibilityUnavailable,
});

const Problem = ({ problem, workspaceId }: { problem: PlanCheckProblem; workspaceId: Guid }) => {
    const text = useTranslation(planCheckText);
    const { fill } = useMessageFormat();
    const { kind, reason, action } = problem;
    const status = kind === PlanCheckKind.missing ? text.missing : kind === PlanCheckKind.short ? text.short
        : fill(text.cannotCheck, { reason: reasonLabels(text)[reason ?? PlanCheckReason.stockNotConfirmed] });
    const market = action.code === PlanCheckActionCode.openMarketItem;
    const target = encodeURIComponent(action.target);
    const workspace = workspaceId.toString();
    const destination = market ? `/market/items/${target}?workspace=${workspace}` : `/inventory?workspace=${workspace}&character=${target}`;
    return <li className='raid-prep-item'>
        <div className='raid-prep-stack raid-prep-stack--tight raid-prep-stack--start'>
            <strong className='raid-prep-wrap'>{problem.itemName ?? `#${problem.itemId}`} · {status}</strong>
            <p className='raid-prep-body'>{fill(text.quantity, { needed: problem.needed, held: problem.held ?? text.unknownQuantity })}</p>
            <AtlasLinkButton size='small' variant='outline' to={destination}>{market ? text.openMarketItem : text.reviewInventory}</AtlasLinkButton>
        </div>
    </li>;
};

const PlanCheckResult = ({ check }: { check: RaidPrepPlanCheck }) => {
    const text = useTranslation(planCheckText);
    const { fill } = useMessageFormat();
    const { missing, short, cannotCheck } = check.summary;
    const total = missing + short + cannotCheck;
    const breakdown = [missing ? fill(text.missingCount, { count: missing }) : '', short ? fill(text.shortCount, { count: short }) : '',
        cannotCheck ? fill(text.cannotCheckCount, { count: cannotCheck }) : ''].filter(Boolean).join(', ');
    const headline = total === 0 ? text.clear : fill(total === 1 ? text.oneProblem : text.manyProblems, { total, breakdown });
    return <>
        <HeadlineCard ariaLabel={text.title} label={text.title} value={headline} basis={fill(text.basis, { runs: check.plannedRuns })} />
        {check.problems.length > 0 && <ul className='raid-prep-list'>
            {check.problems.map(problem => <Problem key={problem.itemId} problem={problem} workspaceId={check.workspaceId} />)}
        </ul>}
    </>;
};

export const RaidPrepPlanCheckView = ({ workspaceId, assignmentId }: { workspaceId: Guid; assignmentId: Guid }) => {
    const text = useTranslation(planCheckText);
    const id = useId();
    const [runs, setRuns] = useState<number | null>(1);
    const [requestedRuns, setRequestedRuns] = useState<number>();
    const request = requestedRuns === undefined ? undefined : { workspaceId, assignmentId, plannedRuns: requestedRuns };
    const [result, refresh] = CheckRaidPrepAssignment.when(!!request).use(request);
    const check = result.hasData && result.data?.plannedRuns === runs ? result.data : undefined;
    const valid = runs !== null && Number.isInteger(runs) && runs >= 1 && runs <= maximumRuns;
    return <section className='raid-prep-form raid-prep-form--small' aria-labelledby={`${id}-title`}>
        <h4 id={`${id}-title`} className='raid-prep-subheading'>{text.title}</h4>
        {request && requestedRuns === runs && <QueryState {...result} hasData={!!check} isEmpty={!check} emptyMessage={text.unavailable}>
            {check && <PlanCheckResult check={check} />}
        </QueryState>}
        <p id={`${id}-scope`} className='raid-prep-body raid-prep-muted'>{text.scope}</p>
        <form className='raid-prep-row raid-prep-row--form' onSubmit={event => {
            event.preventDefault();
            if (!valid || result.isPerforming) return;
            if (runs === requestedRuns) void refresh(request);
            else setRequestedRuns(runs);
        }}>
            <div className='raid-prep-field'>
                <label htmlFor={`${id}-runs`}>{text.runs}</label>
                <NumberInput id={`${id}-runs`} value={runs} onChange={setRuns} aria-describedby={`${id}-scope`}
                    min={1} max={maximumRuns} useGrouping={false} maximumFractionDigits={0} invalid={!valid} />
            </div>
            <Button type='submit' size='small' variant='outline' disabled={!valid || result.isPerforming}>{text.runCheck}</Button>
        </form>
    </section>;
};
