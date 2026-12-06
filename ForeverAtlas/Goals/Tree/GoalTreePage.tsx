// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Chip, Stack, TextField, Typography } from '@mui/material';
import { QueryState } from '../../Design/QueryState';
import { designText } from '../../Design/designText';
import { GuildPointsSummary } from '../../Agenda/GuildPoints/GuildPointsSummary';
import { useCharacterNames } from '../../Farming/useCharacterNames';
import { useCommandRunner } from '../../Farming/useCommandRunner';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { RecentChangeKind } from '../../Workspaces/Changes/RecentChangeKind';
import { useUndoToast } from '../../Workspaces/Changes/UndoToast';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CommittedGoldPanel } from '../Gold/Committed/CommittedGoldPanel';
import { useGoldFeasibility } from '../Gold/Feasibility/GoldFeasibility';
import { GoalMeasure } from './GoalMeasure';
import { ArchiveAccountGoal } from './Archiving/Archiving';
import { MarkAccountGoalCompletion } from './Completing/Completing';
import { GoalTreeInWorkspace } from './Overview/Overview';
import { useBulkSelection } from '../../Design/BulkEdit/bulkEdit';
import { GoalBulkEdit } from './GoalBulkEdit';
import { GoalForm, GoalFormMode } from './GoalForm';
import { GoalNode, GoalNodeActions } from './GoalNode';
import { goalIdsForItemName, GoalView } from './goalTreeModel';
import { useGoalItems } from './useGoalItems';
import { goalTreeText } from './goalTreeText';

const formKey = (mode: GoalFormMode) => mode.kind === 'define' ? `define:${mode.parent?.goalId.toString() ?? ''}` : `${mode.kind}:${mode.goal.goalId.toString()}`;

const goldGoalCards = (goals: readonly GoalView[]) => {
    const cards = new Map<string, string>();
    for (const goal of goals) {
        const goldId = goal.target.goldGoalId?.toString();
        if (goldId && !cards.has(goldId)) cards.set(goldId, goal.goalId.toString());
    }
    return cards;
};

const GoalTree = ({ workspaceId }: { workspaceId: string }) => {
    const { page: text, node } = useTranslation(goalTreeText);
    const { query } = useTranslation(designText);
    const format = useMessageFormat();
    const characters = useCharacterNames(workspaceId);
    const id = Guid.parse(workspaceId);
    const [result] = GoalTreeInWorkspace.use({ workspaceId: id });
    const catalog = useGoalItems(id);
    const [itemSearch, setItemSearch] = useState('');
    const [mark] = MarkAccountGoalCompletion.use();
    const [archive] = ArchiveAccountGoal.use();
    const runner = useCommandRunner();
    const undoToast = useUndoToast(id);
    const selection = useBulkSelection();
    const [localMode, setMode] = useState<GoalFormMode>({ kind: 'define' });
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
    const visibleIds = term ? goalIdsForItemName(goals, catalog.names, term, format.locale) : undefined;
    const roots = goals.filter(goal => !goal.parentId && (!visibleIds || visibleIds.has(goal.goalId.toString())));
    // Asked again when a linked gold goal or its observed gold changes; the detail on Ledger carries the evidence.
    const goldFeasibility = useGoldFeasibility(workspaceId, JSON.stringify(goals
        .filter(goal => goal.target.measure === GoalMeasure.gold)
        .map(goal => [goal.target.goldGoalId?.toString(), goal.observed, goal.required, goal.deadline])));

    const open = (next: GoalFormMode) => {
        clearRequestedEdit();
        setMode(next);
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
                return mark.execute();
            }, node.commandFailed);
        },
        onArchive: (goal: GoalView) => {
            if (mode.kind !== 'define' || mode.parent) { clearRequestedEdit(); setMode({ kind: 'define' }); }
            undoToast.expect({ kind: RecentChangeKind.goalArchived, goalId: goal.goalId });
            void runner.run(() => {
                archive.workspaceId = Guid.parse(workspaceId);
                archive.goalId = goal.goalId;
                return archive.execute();
            }, node.commandFailed).then(archived => { if (!archived) undoToast.cancel(); });
        },
    };

    return (
        <Stack spacing={2}>
            <GuildPointsSummary workspaceId={id} characters={characters.options} />
            <GoalBulkEdit workspaceId={id} goals={goals} visibleIds={visibleIds} selection={selection} characters={characters}
                onApplied={() => { clearRequestedEdit(); setMode({ kind: 'define' }); }} />
            <QueryState {...result} isEmpty={goals.length === 0} emptyMessage={text.empty}>
                <Box sx={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 1 }}>
                    {overview?.containsDemoData && <Chip size='small' color='warning' label={text.demoData} />}
                    <Typography role='status'>
                        {format.fill(text.summary, { open: overview?.openGoals ?? 0, leaves: overview?.openLeafGoals ?? 0, overdue: overview?.overdueGoals ?? 0 })}
                    </Typography>
                </Box>
                <TextField size='small' type='search' label={text.findItemGoals} value={itemSearch}
                    onChange={event => setItemSearch(event.target.value)}
                    error={!!catalog.error}
                    helperText={catalog.error}
                    sx={{ maxWidth: 380 }} />
                {visibleIds?.size === 0 && !catalog.error && (
                    <Typography role='status' color='text.secondary'>{catalog.loading ? query.loading : text.noItemGoalsMatch}</Typography>
                )}
                <Box component='ul' aria-label={text.treeLabel} sx={{ m: 0, p: 0, display: 'flex', flexDirection: 'column', gap: 1 }}>
                    {roots.map(goal => <GoalNode key={goal.goalId.toString()} goal={goal} goals={goals} visibleIds={visibleIds} itemNames={catalog.names} characters={characters} workspaceId={workspaceId} actions={actions} goldFeasibility={goldFeasibility} />)}
                </Box>
            </QueryState>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
            <GoalForm
                key={`${formKey(mode)}:${formRound}`}
                workspaceId={workspaceId}
                mode={mode}
                goals={goals}
                options={overview?.options}
                characters={characters}
                catalog={catalog}
                onDone={() => {
                    clearRequestedEdit();
                    setMode({ kind: 'define' });
                    setFormRound(round => round + 1);
                }}
            />
            <CommittedGoldPanel workspaceId={workspaceId} goalCards={goldGoalCards(goals)} />
            {undoToast.element}
        </Stack>
    );
};

/** The goal tree of the selected workspace: authored goals, observed progress and next steps. */
export const GoalTreePage = () => {
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const { page: text } = useTranslation(goalTreeText);
    return (
        <Stack spacing={2}>
            <Typography variant='h1' component='h1'>{text.title}</Typography>
            <Typography color='text.secondary'>{text.intro}</Typography>
            {selected
                ? <GoalTree key={selected.id.toString()} workspaceId={selected.id.toString()} />
                : <Typography>{isLoading ? text.loadingWorkspaces : isFailed ? text.workspacesFailed : text.chooseWorkspace}</Typography>}
        </Stack>
    );
};
