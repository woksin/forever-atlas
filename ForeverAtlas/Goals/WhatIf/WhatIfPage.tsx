// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { NativeCardTable } from '../../Design/NativeCardTable';
import { DemoChip } from '../../Design/Planning';
import { QueryState } from '../../Design/QueryState';
import { LiquidationForWorkspace } from '../../Inventory/Valuation/Liquidation/Liquidation';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useSelectedMarket } from '../../Market/useSelectedMarket';
import type { Range } from './Range';
import { SandboxBaselineForWorkspace, type SandboxBaseline } from './SandboxBaseline';
import { ScenarioControls, useGoldRange, useScenario } from './ScenarioControls';
import { day, saleRange, simulate } from './simulate';
import { whatIfText } from './whatIfText';
import './whatIf.css';

interface Projection {
    finish?: Range;
    remaining?: Range;
}

const ProjectionCell = ({ value, baseline, gold }: { value: Projection; baseline?: Range; gold?: boolean }) => {
    const text = useTranslation(whatIfText);
    const format = useMessageFormat();
    const goldRange = useGoldRange();
    const date = new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium', timeZone: 'UTC' });
    const { finish, remaining } = value;
    const deltas = finish && baseline ? [(finish.low - baseline.low) / day, (finish.high - baseline.high) / day] : undefined;
    return <td>
        <div>{finish ? format.fill(text.range, { low: date.format(finish.low), high: date.format(finish.high) }) : text.unknown}</div>
        {deltas && <div className='goals-secondary'>{format.fill(text.shift, {
            low: Math.floor(Math.min(...deltas)) || 0, high: Math.ceil(Math.max(...deltas)) || 0,
        })}</div>}
        {gold && <div className='goals-secondary'>{format.fill(text.remaining, { range: remaining ? goldRange(remaining.low, remaining.high) : text.unknown })}</div>}
    </td>;
};

const Comparison = ({ baseline, a, b }: { baseline: SandboxBaseline; a: ReturnType<typeof simulate>; b: ReturnType<typeof simulate> }) => {
    const text = useTranslation(whatIfText);
    const format = useMessageFormat();
    const base = simulate(baseline);
    const render = (key: string, label: string, original: Projection, first: Projection, second: Projection, gold?: boolean) => <tr key={key}>
        <th scope='row'>{label}</th>
        <ProjectionCell value={original} gold={gold} />
        <ProjectionCell value={first} baseline={original.finish} gold={gold} />
        <ProjectionCell value={second} baseline={original.finish} gold={gold} />
    </tr>;
    const dateRow = (key: string, label: string, bucket: 'level' | 'profession' | 'tree', index: number) =>
        render(key, label, { finish: base[bucket][index] }, { finish: a[bucket][index] }, { finish: b[bucket][index] });
    const { goldGoals, levels, professions, treeGoals } = baseline;
    if (goldGoals.length + levels.length + professions.length + treeGoals.length === 0)
        return <p className='goals-body goals-secondary'>{text.empty}</p>;

    return <NativeCardTable aria-label={text.comparison}>
        <thead><tr>
            <th scope='col'>{text.goal}</th>
            <th scope='col'>{text.baseline}</th>
            <th scope='col'>{text.scenarioA}</th>
            <th scope='col'>{text.scenarioB}</th>
        </tr></thead>
        <tbody>
            {goldGoals.map((goal, index) => render(`gold:${goal.id}`, format.fill(text.goldGoal, { name: goal.name }),
                base.gold[index], a.gold[index], b.gold[index], true))}
            {levels.map(({ characterId, name, target }, index) => dateRow(`level:${characterId}`,
                target == null ? format.fill(text.levelUnknown, { name }) : format.fill(text.level, { name, target }), 'level', index))}
            {professions.map(({ characterId, name, profession, target }, index) => dateRow(`profession:${characterId}:${profession}`,
                profession == null ? format.fill(text.mixedSources, { name }) : target == null ? format.fill(text.professionUnknown, { name, profession })
                    : format.fill(text.profession, { name, profession, target }), 'profession', index))}
            {treeGoals.map((goal, index) => dateRow(`tree:${goal.id}`, goal.name, 'tree', index))}
        </tbody>
    </NativeCardTable>;
};

const useSaleContributors = (workspaceId: Guid, marketKey: string | undefined, marketLoading: boolean) => {
    const [result] = LiquidationForWorkspace.when(!marketLoading).use({ workspaceId, marketKey });
    const available = !marketLoading && result.isReady && result.isSuccess && result.isAuthorized;
    return { contributors: available ? result.data?.contributors ?? [] : [], loading: marketLoading || result.isPerforming };
};

const WorkspaceSandbox = ({ workspaceId, baseline, marketKey, marketLoading }: {
    workspaceId: Guid; baseline: SandboxBaseline; marketKey?: string; marketLoading: boolean;
}) => {
    const text = useTranslation(whatIfText);
    const format = useMessageFormat();
    const a = useScenario(`forever-atlas:what-if:${workspaceId}:a`);
    const b = useScenario(`forever-atlas:what-if:${workspaceId}:b`);
    const { contributors, loading } = useSaleContributors(workspaceId, marketKey, marketLoading);
    const hours = baseline.observedHoursPerWeek;
    const run = (value: typeof a.value) => simulate(baseline, value, saleRange(value.saleIds ?? [], contributors));
    return <section className='goals-column goals-column--gap-2' aria-label={text.title}>
        <p className='goals-body'>{text.assumptions}{baseline.isDemo && <> <DemoChip /></>}</p>
        <p className='goals-body goals-secondary'>{hours == null ? text.noObservedHours
            : format.fill(text.observedHours, { hours: format.number(hours, 1) })} {text.storage}</p>
        <div className='what-if-layout'>
            <div className='goals-column goals-column--gap-2'>
                <ScenarioControls title={text.scenarioA} baseline={baseline} state={a} contributors={contributors} loadingItems={loading} />
                <ScenarioControls title={text.scenarioB} baseline={baseline} state={b} contributors={contributors} loadingItems={loading} />
            </div>
            <Comparison baseline={baseline} a={run(a.value)} b={run(b.value)} />
        </div>
    </section>;
};

export const WhatIfPage = ({ workspaceId }: { workspaceId: Guid }) => {
    const [result] = SandboxBaselineForWorkspace.use({ workspaceId });
    const { selected, isLoading } = useSelectedMarket();
    const baseline = result.data?.[0];
    return <QueryState {...result} hasData={result.hasData} isEmpty={!baseline}>
        {baseline && <WorkspaceSandbox key={`${workspaceId}:${selected?.key ?? ''}`} workspaceId={workspaceId} baseline={baseline}
            marketKey={selected?.key} marketLoading={isLoading} />}
    </QueryState>;
};
