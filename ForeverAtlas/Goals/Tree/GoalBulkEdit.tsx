// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button, MenuItem, TextField, Typography } from '@mui/material';
import { BulkCharacterSelect } from '../../Design/BulkEdit/BulkCharacterSelect';
import { BulkEditBar } from '../../Design/BulkEdit/BulkEditBar';
import { BulkEditDialog } from '../../Design/BulkEdit/BulkEditDialog';
import { BulkPreviewRow, BulkSelection, BulkStep, runBulkSteps } from '../../Design/BulkEdit/bulkEdit';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useGroupUndoToast } from '../../Workspaces/Changes/GroupUndoToast';
import { RecentChangeKind } from '../../Workspaces/Changes/RecentChangeKind';
import { ExpectedChange } from '../../Workspaces/Changes/UndoToast';
import { ArchiveAccountGoal } from './Archiving/Archiving';
import { MarkAccountGoalCompletion } from './Completing/Completing';
import { EditAccountGoal } from './Editing/Editing';
import { GoalMeasure } from './GoalMeasure';
import { GoalState } from './Overview/GoalState';
import { flattenGoals, GoalView, subtreeIds } from './goalTreeModel';
import { goalTreeText } from './goalTreeText';

type Action = 'owners' | 'done' | 'archive';
type Scope = 'characters' | 'workspace';
type Planned = BulkPreviewRow & { goal: GoalView };

// The measures EditAccountGoal refuses without an owner character.
const needsOwner = (measure: GoalMeasure) => measure === GoalMeasure.level || measure === GoalMeasure.reputation || measure === GoalMeasure.professionSkill;

interface GoalBulkEditProps {
    workspaceId: Guid;
    goals: readonly GoalView[];
    selection: BulkSelection;
    characters: CharacterNames;
    /** Called after anything was saved, so an open form for a changed goal can be closed. */
    onApplied: () => void;
}

/**
 * Bulk changes to the ticked goals: owners (characters or the whole workspace), the done mark and archiving. Each
 * goal is saved with its existing single-goal command, and the whole step gets one Undo (ADR 0189).
 */
export const GoalBulkEdit = ({ workspaceId, goals, selection, characters, onApplied }: GoalBulkEditProps) => {
    const { bulk: text, node } = useTranslation(goalTreeText);
    const format = useMessageFormat();
    const [edit] = EditAccountGoal.use();
    const [mark] = MarkAccountGoalCompletion.use();
    const [archive] = ArchiveAccountGoal.use();
    const undoToast = useGroupUndoToast(workspaceId);
    const [action, setAction] = useState<Action>();
    const [scope, setScope] = useState<Scope>('characters');
    const [owners, setOwners] = useState<string[]>([]);

    // Tree order, so the preview reads like the screen. A goal archived since it was ticked is simply no longer listed.
    const selected = flattenGoals(goals).map(entry => entry.goal).filter(goal => selection.has(goal.goalId.toString()));
    const ownersLabel = (ids: readonly { toString(): string }[]) =>
        ids.length === 0 ? node.wholeWorkspace : ids.map(id => characters.nameOf(id)).join(', ');

    const ownerRow = (goal: GoalView): Planned => {
        const next = scope === 'workspace' ? [] : owners;
        const current = goal.owners.map(String);
        const same = current.length === next.length && current.every(id => next.includes(id));
        const skip = scope === 'characters' && next.length === 0 ? text.chooseOwners
            : next.length === 0 && needsOwner(goal.target.measure) ? text.needsOwner
            : same ? text.sameOwners : undefined;
        return { goal, key: goal.goalId.toString(), label: goal.name, before: ownersLabel(goal.owners), after: ownersLabel(next), skip };
    };
    const doneRow = (goal: GoalView): Planned => ({
        goal, key: goal.goalId.toString(), label: goal.name, before: text.notMarked, after: text.marked,
        skip: goal.markedDoneAt ? text.alreadyMarked : goal.state === GoalState.reached ? text.alreadyReached : undefined,
    });
    const archiveRow = (goal: GoalView): Planned => {
        const id = goal.goalId.toString();
        const below = subtreeIds(goals, id).size - 1;
        const underSelected = selected.some(other => other.goalId.toString() !== id && subtreeIds(goals, other.goalId.toString()).has(id));
        return {
            goal, key: id, label: goal.name, before: text.inTree,
            after: below > 0 ? format.fill(text.archivedWithSubGoals, { count: below }) : text.archived,
            skip: underSelected ? text.withParent : undefined,
        };
    };
    const rows = !action ? [] : selected.map(action === 'owners' ? ownerRow : action === 'done' ? doneRow : archiveRow);

    const stepFor = (goal: GoalView): BulkStep<ExpectedChange> => {
        const goalId = goal.goalId;
        if (action === 'owners') return {
            label: goal.name, tag: { kind: RecentChangeKind.goalEdited, goalId },
            run: () => {
                edit.workspaceId = workspaceId;
                edit.goalId = goalId;
                edit.target = goal.target as typeof edit.target;
                edit.owners = (scope === 'workspace' ? [] : owners).map(id => Guid.parse(id));
                edit.keepDeadline = true;
                edit.deadline = undefined as typeof edit.deadline;
                return edit.execute();
            },
        };
        if (action === 'done') return {
            label: goal.name, tag: { kind: RecentChangeKind.goalMarkedDone, goalId },
            run: () => {
                mark.workspaceId = workspaceId;
                mark.goalId = goalId;
                mark.completed = true;
                return mark.execute();
            },
        };
        return {
            label: goal.name, tag: { kind: RecentChangeKind.goalArchived, goalId },
            run: () => {
                archive.workspaceId = workspaceId;
                archive.goalId = goalId;
                return archive.execute();
            },
        };
    };

    const apply = async () => {
        const after = undoToast.mark();
        const outcome = await runBulkSteps(rows.filter(row => !row.skip).map(row => stepFor(row.goal)), node.commandFailed);
        undoToast.expect(outcome.tags, after);
        return outcome;
    };
    const close = (applied: boolean) => {
        setAction(undefined);
        if (!applied) return;
        selection.clear();
        onApplied();
    };
    const title = action === 'owners' ? text.ownersTitle : action === 'done' ? text.doneTitle : text.archiveTitle;

    return <>
        <BulkEditBar count={selected.length} onClear={selection.clear}>
            <Button size='small' variant='outlined' onClick={() => setAction('owners')}>{text.owners}</Button>
            <Button size='small' variant='outlined' onClick={() => setAction('done')}>{text.markDone}</Button>
            <Button size='small' variant='outlined' onClick={() => setAction('archive')}>{text.archive}</Button>
        </BulkEditBar>
        {action && (
            <BulkEditDialog title={title} rows={rows} undoable ready={action !== 'owners' || scope === 'workspace' || owners.length > 0}
                onApply={apply} onClose={close}>
                {action === 'owners' && <>
                    <Typography variant='body2' color='text.secondary'>{text.ownersHelp}</Typography>
                    <TextField select size='small' label={text.scope} value={scope} sx={{ maxWidth: 260 }}
                        onChange={event => setScope(event.target.value as Scope)}>
                        <MenuItem value='characters'>{text.scopeCharacters}</MenuItem>
                        <MenuItem value='workspace'>{text.scopeWorkspace}</MenuItem>
                    </TextField>
                    {scope === 'characters' && <BulkCharacterSelect multiple characters={characters} value={owners} onChange={setOwners} />}
                </>}
            </BulkEditDialog>
        )}
        {undoToast.element}
    </>;
};
