// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, Checkbox } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Dropdown } from '@cratis/components/Dropdown';
import { Panel } from '../../../Design/Planning';
import type { CharacterDirectoryEntry } from '../Directory/Directory';
import { CharacterRoleFormViewModel } from './CharacterRoleFormViewModel';
import { SetCharacterRoles } from './Roles';
import { characterRolesText } from './characterRolesText';
import { roleOptions } from './roleOptions';
import './roles.css';

const RoleForm = withViewModel<CharacterRoleFormViewModel, { character: CharacterDirectoryEntry }>(CharacterRoleFormViewModel, ({ viewModel: form, props: { character } }) => {
    const text = useTranslation(characterRolesText);
    const rolesCommand = SetCharacterRoles.use();
    const { busy, errors, succeeded } = form;
    const stored = character.roles ?? [];
    const roles = form.rolesOf(stored);
    const changed = form.hasChanged(stored);

    return <div className='role-form'>
        <div className='role-form__options' role='group' aria-label={text.title}>
            {roleOptions.map(({ value, label }) => <Checkbox key={value} label={text[label]} checked={roles.includes(value)} disabled={busy}
                onChange={checked => form.toggle(stored, value, checked)} />)}
        </div>
        <Button className='role-form__save' disabled={busy || !changed} onClick={() => void form.save(character, rolesCommand, text.failed)} label={text.save} />
        {succeeded && !changed && <div role='alert'><Message severity='success' text={text.saved} live={false} /></div>}
        {errors.map(error => <Message key={error} severity='error' text={error} />)}
    </div>;
});

/** Edits roles on an active roster entry, independently of the roster's current role filter. */
export const CharacterRolesEditor = ({ roster }: { roster: readonly CharacterDirectoryEntry[] }) => {
    const text = useTranslation(characterRolesText);
    const pickerId = useId();
    const [selectedId, setSelectedId] = useState('');
    const selected = roster.find(character => character.id.toString() === selectedId) ?? roster[0];
    const selectedKey = selected?.id.toString() ?? '';
    return <Panel title={text.title}>
        <div className='role-picker'>
            <label id={`${pickerId}-label`} htmlFor={pickerId}>{text.character}</label>
            <Dropdown<string | null> id={pickerId} aria-labelledby={`${pickerId}-label`} placeholder='' value={selectedKey}
                onChange={value => { if (value != null) setSelectedId(value); }}
                options={roster.map(character => ({ value: character.id.toString(), label: `${character.name.toString()} · ${character.id.toString().slice(0, 8)}` }))} />
        </div>
        {selected && <RoleForm key={selectedKey} character={selected} />}
    </Panel>;
};
