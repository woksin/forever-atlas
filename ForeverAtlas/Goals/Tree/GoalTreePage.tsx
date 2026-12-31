// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useId, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, Tabs, TextInput } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { QueryState } from '../../Design/QueryState';
import { designText } from '../../Design/designText';
import { GuildPointsSummary } from '../../Agenda/GuildPoints/GuildPointsSummary';
import { useCharacterNames } from '../../Farming/useCharacterNames';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { RecentChangeKind } from '../../Workspaces/Changes/RecentChangeKind';
import { useUndoToast } from '../../Workspaces/Changes/UndoToast';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CommittedGoldPanel } from '../Gold/Committed/CommittedGoldPanel';
import { useGoldFeasibility } from '../Gold/Feasibility/GoldFeasibility';
import { WhatIfPage } from '../WhatIf/WhatIfPage';
import { whatIfText } from '../WhatIf/whatIfText';
import { GoalMeasure } from './GoalMeasure';
import { ArchiveAccountGoal } from './Archiving/Archiving';
import { MarkAccountGoalCompletion } from './Completing/Completing';
import { GoalTreeInWorkspace } from './Overview/Overview';
import { GoalState } from './Overview/GoalState';
import { GoalPaceInWorkspace } from './Pace/GoalPace';
import { GoalPaceState } from './Pace/GoalPaceState';
import { useBulkSelection } from '../../Design/BulkEdit/bulkEdit';
import { GoalBulkEdit } from './GoalBulkEdit';
import '../Goals.css';
import { GoalForm, GoalFormMode } from './GoalForm';
import { GoalNode, GoalNodeActions } from './GoalNode';
import { GoalTreePageViewModel } from './GoalTreePageViewModel';
import { goalIdsForItemName, goalIdsWithAncestors, GoalView } from './goalTreeModel';
import { useGoalItems } from './useGoalItems';
import { goalTreeText } from './goalTreeText';
import { RoadmapView } from './Roadmap/RoadmapView';
import { roadmapText } from './Roadmap/roadmapText';

const formKey = (mode: GoalFormMode) => mode.kind === 'define' ? `define:${mode.parent?.goalId.toString() ?? ''}` : `${mode.kind}:${mode.goal.goalId.toString()}`;

const goldGoalCards = (goals: readonly GoalView[]) => {
    const cards = new Map<string, string>();
    for (const goal of goals) {
        const goldId = goal.target.goldGoalId?.toString();
        if (goldId && !cards.has(goldId)) cards.set(goldId, goal.goalId.toString());
    }
    return cards;
};

const GoalTree = withViewModel<GoalTreePageViewModel, { workspaceId: string }>(GoalTreePageViewModel, ({ viewModel: runner, props: { workspaceId } }) => {
    const { page: text, node, pace: paceText } = useTranslation(goalTreeText);
    const { query } = useTranslation(designText);
    const format = useMessageFormat();
    const characters = useCharacterNames(workspaceId);
    const id = Guid.parse(workspaceId);
    const [result] = GoalTreeInWorkspace.use({ workspaceId: id });
    const [paceResult] = GoalPaceInWorkspace.use({ workspaceId: id });
    const paceByGoal = new Map(paceResult.data?.map(pace => [pace.goalId.toString(), pace]));
    const catalog = useGoalItems(id);
    const [itemSearch, setItemSearch] = useState('');
    const [behindOnly, setBehindOnly] = useState(false);
    const searchId = useId();
    const searchErrorId = useId();
    const [mark] = MarkAccountGoalCompletion.use();
    const [archive] = ArchiveAccountGoal.use();
    const undoToast = useUndoToast(id);
    const selection = useBulkSelection();
    const [localMode, setMode] = useState<GoalFormMode>({ kind: 'define' });
    const [formChoice, chooseForm] = useState<boolean>();
    const [params, setParams] = useSearchParams();
    const requestedEdit = params.get('edit');
    const clearRequestedEdit = () => {
        if (!requestedEdit) return;
        const next = new URLSearchParams(params);
        next.delete('edit');
        setParams(next, { replace: true });
    };
    // Bumped after each save so a finished form starts empty again.
    const [formRound, setFormRound] = useState(0);
    const overview = result.data?.[0];
    const goals = overview?.goals ?? [];
    const requestedGoal = requestedEdit ? goals.find(goal => goal.goalId.toString() === requestedEdit) : undefined;
    const requestedGoalId = requestedGoal?.goalId.toString();
    useEffect(() => {
        if (requestedGoalId) document.getElementById('goal-form-title')?.scrollIntoView({ block: 'start' });
    }, [requestedGoalId]);
    const mode: GoalFormMode = requestedGoal ? { kind: 'details', goal: requestedGoal } : localMode;
    const term = itemSearch.trim().toLocaleLowerCase(format.locale);
    const visibleIds = behindOnly ? goalIdsWithAncestors(goals, goal =>
        goal.state !== GoalState.reached && goal.state !== GoalState.markedDone &&
        paceByGoal.get(goal.goalId.toString())?.state === GoalPaceState.behind)
        : term ? goalIdsForItemName(goals, catalog.names, term, format.locale) : undefined;
    const roots = goals.filter(goal => !goal.parentId && (!visibleIds || visibleIds.has(goal.goalId.toString())));
    // Asked again when a linked gold goal or its observed gold changes; the detail on Ledger carries the evidence.
    const goldFeasibility = useGoldFeasibility(workspaceId, JSON.stringify(goals
        .filter(goal => goal.target.measure === GoalMeasure.gold)
        .map(goal => [goal.target.goldGoalId?.toString(), goal.observed, goal.required, goal.deadline])));

    const open = (next: GoalFormMode) => {
        clearRequestedEdit();
        setMode(next);
        chooseForm(true);
        document.getElementById('goal-form-title')?.scrollIntoView({ block: 'nearest' });
    };
    const actions: GoalNodeActions = {
        busy: runner.busy,
        selection,
        onAddSubGoal: goal => open({ kind: 'define', parent: goal }),
        onRename: goal => open({ kind: 'rename', goal }),
        onEdit: goal => open({ kind: 'details', goal }),
        onLinks: goal => open({ kind: 'links', goal }),
        onMark: (goal: GoalView, completed: boolean) => {
            void runner.run(() => {
                mark.workspaceId = Guid.parse(workspaceId);
                mark.goalId = goal.goalId;
                mark.completed = completed;
                return mark;
            }, node.commandFailed);
        },
        onArchive: (goal: GoalView) => {
            if (mode.kind !== 'define' || mode.parent) { clearRequestedEdit(); setMode({ kind: 'define' }); }
            undoToast.expect({ kind: RecentChangeKind.goalArchived, goalId: goal.goalId });
            void runner.run(() => {
                archive.workspaceId = Guid.parse(workspaceId);
                archive.goalId = goal.goalId;
                return archive;
            }, node.commandFailed).then(archived => { if (!archived) undoToast.cancel(); });
        },
    };

    const tree = <ul aria-label={text.treeLabel} className='goals-list goals-list--stacked'>
        {roots.map(goal => <GoalNode key={goal.goalId.toString()} goal={goal} goals={goals} visibleIds={visibleIds} itemNames={catalog.names} characters={characters} workspaceId={workspaceId} actions={actions} goldFeasibility={goldFeasibility} paceByGoal={paceByGoal} />)}
    </ul>;

    return (
        <div className='goals-column goals-column--gap-2'>
            <GuildPointsSummary workspaceId={id} characters={characters.options} />
            <GoalBulkEdit workspaceId={id} goals={goals} visibleIds={visibleIds} selection={selection} characters={characters}
                onApplied={() => { clearRequestedEdit(); setMode({ kind: 'define' }); }} />
            <QueryState {...result} hasData={result.hasData} isEmpty={goals.length === 0} emptyMessage={text.empty}>
                <div className='goals-row'>
                    {overview?.containsDemoData && <Tag severity='warn' value={text.demoData} />}
                    <p className='goals-body' role='status'>
                        {format.fill(text.summary, { open: overview?.openGoals ?? 0, leaves: overview?.openLeafGoals ?? 0, overdue: overview?.overdueGoals ?? 0 })}
                    </p>
                </div>
                <div className='goals-row'>
                    <Button type='button' variant='outline' aria-pressed={behindOnly} onClick={() => setBehindOnly(value => !value)}>{paceText.filter}</Button>
                </div>
                {!behindOnly && <>
                    <div className='goals-field goals-field-narrow'>
                        <label htmlFor={searchId} className='goals-field__label'>{text.findItemGoals}</label>
                        <TextInput id={searchId} type='search' value={itemSearch} onChange={setItemSearch}
                            invalid={!!catalog.error} aria-describedby={catalog.error ? searchErrorId : undefined} />
                        {catalog.error && <span id={searchErrorId} className='goals-field__error'>{catalog.error}</span>}
                    </div>
                    {visibleIds?.size === 0 && !catalog.error && (
                        <p className='goals-body goals-secondary' role='status'>{catalog.loading ? query.loading : text.noItemGoalsMatch}</p>
                    )}
                </>}
                {behindOnly ? <QueryState {...paceResult} hasData={paceResult.hasData} isEmpty={roots.length === 0} emptyMessage={paceText.noBehind}>
                    {tree}
                </QueryState> : tree}
            </QueryState>
            {runner.error && <Message severity='error' text={runner.error} />}
            <GoalForm
                key={`${formKey(mode)}:${formRound}`}
                workspaceId={workspaceId}
                mode={mode}
                goals={goals}
                options={overview?.options}
                characters={characters}
                catalog={catalog}
                opensItself={!!requestedGoal || (!!overview && goals.length === 0)}
                choice={formChoice}
                onChoose={chooseForm}
                onDone={() => {
                    clearRequestedEdit();
                    setMode({ kind: 'define' });
                    setFormRound(round => round + 1);
                }}
            />
            <CommittedGoldPanel workspaceId={workspaceId} goalCards={goldGoalCards(goals)} />
            {undoToast.element}
        </div>
    );
});

const planningTab = (tab: string | null): tab is 'roadmap' | 'what-if' => tab === 'roadmap' || tab === 'what-if';

/** The authored goal tree and planning views of the selected workspace. */
export const GoalTreePage = () => {
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const { page: text } = useTranslation(goalTreeText);
    const roadmap = useTranslation(roadmapText);
    const whatIf = useTranslation(whatIfText);
    const [params, setParams] = useSearchParams();
    const requestedTab = params.get('tab');
    const activeTab = !params.get('edit') && planningTab(requestedTab) ? requestedTab : 'tree';
    const open = (tab: string) => setParams(previous => {
        const next = new URLSearchParams(previous);
        if (planningTab(tab)) {
            next.set('tab', tab);
            next.delete('edit');
        } else next.delete('tab');
        return next;
    });
    const workspaceKey = selected?.id.toString();
    return (
        <div className='goals-column goals-column--gap-2'>
            <h1 className='goals-h1'>{text.title}</h1>
            <p className='goals-body goals-secondary'>{text.intro}</p>
            {selected && workspaceKey
                ? <Tabs value={activeTab} onChange={open} aria-label={text.views} tabs={[
                    { id: 'tree', label: text.treeLabel, content: <GoalTree key={workspaceKey} workspaceId={workspaceKey} /> },
                    { id: 'roadmap', label: roadmap.title, content: <RoadmapView key={workspaceKey} workspaceId={selected.id} /> },
                    { id: 'what-if', label: whatIf.title, content: <WhatIfPage key={workspaceKey} workspaceId={selected.id} /> },
                ].map(tab => ({ ...tab, content: activeTab === tab.id && tab.content }))} />
                : <p className='goals-body'>{isLoading ? text.loadingWorkspaces : isFailed ? text.workspacesFailed : text.chooseWorkspace}</p>}
        </div>
    );
};
