// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button, Checkbox, FormControlLabel, FormGroup } from '@mui/material';
import { BulkEditBar } from '../../../Design/BulkEdit/BulkEditBar';
import { BulkEditDialog } from '../../../Design/BulkEdit/BulkEditDialog';
import { applyBulkEdit, BulkSelection } from '../../../Design/BulkEdit/bulkEdit';
import { ApplyBulkEdit } from '../../../Workspaces/Changes/BulkEditing/BulkEditing';
import { BulkEditAction } from '../../../Workspaces/Changes/BulkEditing/BulkEditAction';
import { useGroupUndoToast } from '../../../Workspaces/Changes/GroupUndoToast';
import type { CharacterDirectoryEntry } from '../Directory/Directory';
import { CharacterRole } from './CharacterRole';
import { characterRolesText } from './characterRolesText';
import { roleOptions } from './roleOptions';

export const CharacterRolesBulkEdit = ({ workspaceId, rows, selection }: { workspaceId: Guid; rows: readonly CharacterDirectoryEntry[]; selection: BulkSelection }) => {
    const text = useTranslation(characterRolesText);
    const [open, setOpen] = useState(false);
    const [roles, setRoles] = useState<CharacterRole[]>([]);
    const [command, setCommand] = ApplyBulkEdit.use();
    const toast = useGroupUndoToast(workspaceId);
    const active = rows.filter(row => !row.retiredAt);
    const labels = (roles: readonly CharacterRole[]) => roleOptions.filter(option => roles.includes(option.value)).map(option => text[option.label]).join(', ') || '—';
    const preview = active.filter(row => selection.has(row.id.toString())).map(row => {
        const previous = row.roles ?? [];
        return { key: row.id.toString(), label: row.name.toString(), before: labels(previous), after: labels(roles),
            skip: previous.length === roles.length && previous.every(role => roles.includes(role)) ? text.bulkSame : undefined };
    });
    const apply = () => {
        setCommand({ workspaceId, action: BulkEditAction.characterRoles, ids: preview.filter(row => !row.skip).map(row => Guid.parse(row.key)), roles });
        return applyBulkEdit(() => command.execute(), text.bulkFailed, toast.expect);
    };
    return <>
        <BulkEditBar count={preview.length} selection={selection} shown={active.map(row => row.id.toString())}>
            <Button size='small' variant='outlined' onClick={() => { setRoles([]); setOpen(true); }}>{text.bulkChange}</Button>
        </BulkEditBar>
        {open && <BulkEditDialog title={text.bulkChange} rows={preview} undoable onApply={apply} onClose={applied => {
            setOpen(false);
            if (applied) selection.clear();
        }}>
            <FormGroup row>
                {roleOptions.map(({ value, label }) => <FormControlLabel key={value} label={text[label]}
                    control={<Checkbox checked={roles.includes(value)} onChange={(_, checked) => setRoles(current => checked ? [...current, value] : current.filter(role => role !== value))} />} />)}
            </FormGroup>
        </BulkEditDialog>}
        {toast.element}
    </>;
};
