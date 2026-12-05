// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Chip, Stack, Typography } from '@mui/material';
import { QueryState } from '../../Design/QueryState';
import { useCharacterNames } from '../../Farming/useCharacterNames';
import { useCommandRunner } from '../../Farming/useCommandRunner';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { useGoldFeasibility } from '../Gold/Feasibility/GoldFeasibility';
import { GoalMeasure } from './GoalMeasure';
import { ArchiveAccountGoal } from './Archiving/Archiving';
import { MarkAccountGoalCompletion } from './Completing/Completing';
import { GoalTreeInWorkspace } from './Overview/Overview';
import { GoalForm, GoalFormMode } from './GoalForm';
import { GoalNode, GoalNodeActions } from './GoalNode';
import { GoalView } from './goalTreeModel';
import { goalTreeText } from './goalTreeText';

const formKey = (mode: GoalFormMode) => mode.kind === 'define' ? `define:${mode.parent?.goalId.toString() ?? ''}` : `${mode.kind}:${mode.goal.goalId.toString()}`;

const GoalTree = ({ workspaceId }: { workspaceId: string }) => {
    const { page: text, node } = useTranslation(goalTreeText);
    const format = useMessageFormat();
    const characters = useCharacterNames(workspaceId);
    const [result] = GoalTreeInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const [mark] = MarkAccountGoalCompletion.use();
    const [archive] = ArchiveAccountGoal.use();
    const runner = useCommandRunner();
    const [mode, setMode] = useState<GoalFormMode>({ kind: 'define' });
    // Bumped after each save so a finished form starts empty again.
    const [formRound, setFormRound] = useState(0);
    const overview = result.data?.[0];
    const goals = overview?.goals ?? [];
    const roots = goals.filter(goal => !goal.parentId);
    // Asked again when a linked gold goal or its observed gold changes; the detail on Ledger carries the evidence.
    const goldFeasibility = useGoldFeasibility(workspaceId, JSON.stringify(goals
        .filter(goal => goal.target.measure === GoalMeasure.gold)
        .map(goal => [goal.target.goldGoalId?.toString(), goal.observed, goal.required, goal.deadline])));

    const open = (next: GoalFormMode) => {
        setMode(next);
        document.getElementById('goal-form-title')?.scrollIntoView({ block: 'nearest' });
    };
    const actions: GoalNodeActions = {
        busy: runner.busy,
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
            if (mode.kind !== 'define' || mode.parent) setMode({ kind: 'define' });
            void runner.run(() => {
                archive.workspaceId = Guid.parse(workspaceId);
                archive.goalId = goal.goalId;
                return archive.execute();
            }, node.commandFailed);
        },
    };

    return (
        <Stack spacing={2}>
            <QueryState {...result} isEmpty={goals.length === 0} emptyMessage={text.empty}>
                <Box sx={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 1 }}>
                    {overview?.containsDemoData && <Chip size='small' color='warning' label={text.demoData} />}
                    <Typography role='status'>
                        {format.fill(text.summary, { open: overview?.openGoals ?? 0, leaves: overview?.openLeafGoals ?? 0, overdue: overview?.overdueGoals ?? 0 })}
                    </Typography>
                </Box>
                <Box component='ul' aria-label={text.treeLabel} sx={{ m: 0, p: 0, display: 'flex', flexDirection: 'column', gap: 1 }}>
                    {roots.map(goal => <GoalNode key={goal.goalId.toString()} goal={goal} goals={goals} characters={characters} workspaceId={workspaceId} actions={actions} goldFeasibility={goldFeasibility} />)}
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
                onDone={() => {
                    setMode({ kind: 'define' });
                    setFormRound(round => round + 1);
                }}
            />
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
