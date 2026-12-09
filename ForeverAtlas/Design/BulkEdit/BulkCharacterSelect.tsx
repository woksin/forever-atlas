// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import type { CharacterRole } from '../../Characters/Roster/Roles/CharacterRole';
import { characterRolesText } from '../../Characters/Roster/Roles/characterRolesText';
import { roleOptions } from '../../Characters/Roster/Roles/roleOptions';
import type { CharacterNames } from '../../Farming/useCharacterNames';
import { bulkEditText } from './bulkEditText';
import './BulkEdit.css';

interface BulkCharacterSelectProps {
    characters: CharacterNames;
    /** The chosen character IDs; one at most unless `multiple`. */
    value: readonly string[];
    onChange: (value: string[]) => void;
    multiple?: boolean;
    helperText?: string;
}

/**
 * Picks the character (or characters) a bulk change points the rows at. The role filter narrows the list to the
 * characters the player tagged with that role (B-362), and each name carries its roles.
 */
export const BulkCharacterSelect = ({ characters, value, onChange, multiple = false, helperText }: BulkCharacterSelectProps) => {
    const text = useTranslation(bulkEditText);
    const id = useId();
    const roles = useTranslation(characterRolesText);
    const [role, setRole] = useState<CharacterRole | ''>('');
    const shown = characters.options.filter(option => role === '' || option.roles?.includes(role) || value.includes(option.id));
    const matching = characters.options.filter(option => role === '' || option.roles?.includes(role));
    const rolesOf = (option: CharacterNames['options'][number]) =>
        roleOptions.filter(candidate => option.roles?.includes(candidate.value)).map(candidate => roles[candidate.label]).join(', ');

    const roleOptionsList = [{ value: '', label: text.allRoles }, ...roleOptions.map(option => ({ value: String(option.value), label: roles[option.label] }))];
    const characterOptions = shown.map(option => {
        const tagged = rolesOf(option);
        return { value: option.id, label: tagged ? `${option.name} (${tagged})` : option.name };
    });

    return (
        <div className='bulk-character-select'>
            <div className='bulk-character-select__field'>
                <label id={`${id}-role-label`} htmlFor={`${id}-role`}>{text.roleFilter}</label>
                <Dropdown<string | null> id={`${id}-role`} aria-labelledby={`${id}-role-label`} placeholder='' options={roleOptionsList}
                    value={role === '' ? '' : String(role)}
                    onChange={next => setRole(next === null || next === '' ? '' : Number(next) as CharacterRole)} />
            </div>
            <div className='bulk-character-select__field bulk-character-select__field--wide'>
                <label id={`${id}-character-label`} htmlFor={`${id}-character`}>{multiple ? text.characters : text.character}</label>
                {multiple
                    ? <Dropdown<string[]> id={`${id}-character`} aria-labelledby={`${id}-character-label`} aria-describedby={helperText ? `${id}-help` : undefined}
                        multiple placeholder='' options={characterOptions} value={[...value]} onChange={next => onChange(next ?? [])} />
                    : <Dropdown<string | null> id={`${id}-character`} aria-labelledby={`${id}-character-label`} aria-describedby={helperText ? `${id}-help` : undefined}
                        placeholder='' options={characterOptions} value={value[0] ?? null} onChange={next => onChange(next ? [next] : [])} />}
                {helperText && <span id={`${id}-help`} className='bulk-edit-secondary'>{helperText}</span>}
            </div>
            {multiple && role !== '' && matching.length > 0 && (
                <Button size='small' variant='ghost' label={text.chooseAllShown} onClick={() => onChange(matching.map(option => option.id))} />
            )}
            {role !== '' && matching.length === 0 && <span className='bulk-edit-secondary'>{text.noCharactersWithRole}</span>}
        </div>
    );
};
