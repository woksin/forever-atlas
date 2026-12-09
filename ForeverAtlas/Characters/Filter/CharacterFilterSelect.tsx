// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Chip } from '@cratis/components/Display';
import { Dropdown } from '@cratis/components/Dropdown';
import { useEffect, useId, useRef } from 'react';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { charactersText } from '../charactersText';
import { CharacterFilter } from './useCharacterFilter';
import './CharacterFilterSelect.css';

/** A character select with a removable chip for the active `?character=` filter. Renders nothing when the workspace has no characters. */
export const CharacterFilterSelect = ({ characters, filter, autoFocus }: { characters: CharacterNames; filter: CharacterFilter; autoFocus?: boolean }) => {
    const { filter: text } = useTranslation(charactersText);
    const format = useMessageFormat();
    const id = useId();
    const field = useRef<HTMLDivElement>(null);
    useEffect(() => { if (autoFocus) field.current?.querySelector('button')?.focus(); }, [autoFocus]);
    if (characters.options.length === 0) return null;
    return (
        <div className='character-filter-select'>
            <div className='character-filter-select__field' ref={field}>
                <label id={`${id}-label`} htmlFor={id}>{text.character}</label>
                <Dropdown<string | null> id={id} aria-labelledby={`${id}-label`} placeholder='' value={filter.characterId ?? 'all'}
                    onChange={value => { if (value != null) filter.set(value === 'all' ? undefined : value); }}
                    options={[{ value: 'all', label: text.allCharacters }, ...characters.options.map(option => ({ value: option.id, label: option.name }))]} />
            </div>
            {filter.characterId && <Chip label={format.fill(text.showing, { name: characters.nameOf(filter.characterId) })} removable removeAriaLabel={format.fill(text.showing, { name: characters.nameOf(filter.characterId) })} onRemove={() => filter.set(undefined)} />}
        </div>
    );
};
