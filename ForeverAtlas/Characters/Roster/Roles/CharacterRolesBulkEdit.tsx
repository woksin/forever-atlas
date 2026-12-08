// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { Button, Checkbox } from '@cratis/components/Common';
import { BulkEditBar } from '../../../Design/BulkEdit/BulkEditBar';
import { BulkEditDialog } from '../../../Design/BulkEdit/BulkEditDialog';
import { BulkSelection } from '../../../Design/BulkEdit/bulkEdit';
import './roles.css';
import { useGroupUndoToast } from '../../../Workspaces/Changes/GroupUndoToast';
import type { CharacterDirectoryEntry } from '../Directory/Directory';
import { ApplyCharacterRolesBulkEdit } from './BulkEditing/BulkEditing';
import { CharacterRole } from './CharacterRole';
import { CharacterRolesBulkEditViewModel } from './CharacterRolesBulkEditViewModel';
import { characterRolesText } from './characterRolesText';
import { roleOptions } from './roleOptions';

interface CharacterRolesBulkEditProps {
    workspaceId: Guid;
    rows: readonly CharacterDirectoryEntry[];
    selection: BulkSelection;
}

export const CharacterRolesBulkEdit = withViewModel<CharacterRolesBulkEditViewModel, CharacterRolesBulkEditProps>(CharacterRolesBulkEditViewModel, ({ viewModel, props: { workspaceId, rows, selection } }) => {
    const text = useTranslation(characterRolesText);
    const [open, setOpen] = useState(false);
    const [roles, setRoles] = useState<CharacterRole[]>([]);
    const [command] = ApplyCharacterRolesBulkEdit.use();
    const toast = useGroupUndoToast(workspaceId);
    const active = rows.filter(row => !row.retiredAt);
    const labels = (roles: readonly CharacterRole[]) => roleOptions.filter(option => roles.includes(option.value)).map(option => text[option.label]).join(', ') || '—';
    const preview = active.filter(row => selection.has(row.id.toString())).map(row => {
        const previous = row.roles ?? [];
        return { key: row.id.toString(), label: row.name.toString(), before: labels(previous), after: labels(roles),
            skip: previous.length === roles.length && previous.every(role => roles.includes(role)) ? text.bulkSame : undefined };
    });
    const apply = () => viewModel.apply(
        command, { workspaceId, characterIds: preview.filter(row => !row.skip).map(row => Guid.parse(row.key)), roles }, text.bulkFailed, toast.expect);
    return <>
        <BulkEditBar count={preview.length} selection={selection} shown={active.map(row => row.id.toString())}>
            <Button size='small' variant='outline' onClick={() => { setRoles([]); setOpen(true); }} label={text.bulkChange} />
        </BulkEditBar>
        {open && <BulkEditDialog title={text.bulkChange} rows={preview} undoable onApply={apply} onClose={applied => {
            setOpen(false);
            if (applied) selection.clear();
        }}>
            <div className='role-form__options'>
                {roleOptions.map(({ value, label }) => <Checkbox key={value} label={text[label]} checked={roles.includes(value)}
                    onChange={checked => setRoles(current => checked ? [...current, value] : current.filter(role => role !== value))} />)}
            </div>
        </BulkEditDialog>}
        {toast.element}
    </>;
});
