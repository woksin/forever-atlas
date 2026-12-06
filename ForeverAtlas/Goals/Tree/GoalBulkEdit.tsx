// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button, MenuItem, TextField, Typography } from '@mui/material';
import { BulkCharacterSelect } from '../../Design/BulkEdit/BulkCharacterSelect';
import { BulkEditBar } from '../../Design/BulkEdit/BulkEditBar';
import { BulkEditDialog } from '../../Design/BulkEdit/BulkEditDialog';
import { BulkPreviewRow, BulkSelection, applyBulkEdit } from '../../Design/BulkEdit/bulkEdit';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { ApplyBulkEdit } from '../../Workspaces/Changes/BulkEditing/BulkEditing';
import { BulkEditAction } from '../../Workspaces/Changes/BulkEditing/BulkEditAction';
import { useGroupUndoToast } from '../../Workspaces/Changes/GroupUndoToast';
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
    visibleIds?: ReadonlySet<string>;
    selection: BulkSelection;
    characters: CharacterNames;
    /** Called after anything was saved, so an open form for a changed goal can be closed. */
    onApplied: () => void;
}

/** Previews the selected rows before applying one atomic change. */
export const GoalBulkEdit = ({ workspaceId, goals, visibleIds, selection, characters, onApplied }: GoalBulkEditProps) => {
    const { bulk: text, node } = useTranslation(goalTreeText);
    const format = useMessageFormat();
    const [bulk, setBulk] = ApplyBulkEdit.use();
    const undoToast = useGroupUndoToast(workspaceId);
    const [action, setAction] = useState<Action>();
    const [scope, setScope] = useState<Scope>('characters');
    const [owners, setOwners] = useState<string[]>([]);

    // Tree order, so the preview reads like the screen. A goal archived since it was ticked is simply no longer listed.
    const shown = flattenGoals(goals).map(entry => entry.goal).filter(goal => !visibleIds || visibleIds.has(goal.goalId.toString()));
    const selected = shown.filter(goal => selection.has(goal.goalId.toString()));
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

    const apply = () => {
        setBulk({ workspaceId, action: action === 'owners' ? BulkEditAction.goalOwners : action === 'done' ? BulkEditAction.goalDone : BulkEditAction.goalArchive,
            ids: rows.filter(row => !row.skip).map(row => Guid.parse(row.key)), owners: scope === 'workspace' ? [] : owners.map(id => Guid.parse(id)) });
        return applyBulkEdit(() => bulk.execute(), node.commandFailed, undoToast.expect);
    };
    const close = (applied: boolean) => {
        setAction(undefined);
        if (!applied) return;
        selection.clear();
        onApplied();
    };
    const title = action === 'owners' ? text.ownersTitle : action === 'done' ? text.doneTitle : text.archiveTitle;

    return <>
        <BulkEditBar count={selected.length} selection={selection} shown={shown.map(goal => goal.goalId.toString())}>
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
