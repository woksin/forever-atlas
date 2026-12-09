// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { Message } from '@cratis/components/Display';
import { onboardingText } from '../../onboardingText';
import { CharacterDirectoryEntry, CharactersInWorkspace } from '../../../Characters/Roster/Directory/Directory';
import { CharacterMappingRowViewModel } from './CharacterMappingRowViewModel';
import { SetCharacterContext } from './Mapping';
import { characterFactions as factions, isMissingContext as isMissing, needsCharacterMapping } from './needsCharacterMapping';
import './CharacterMapping.css';

const regions = ['US', 'EU', 'KR', 'TW', 'CN', 'OC'];

const unknownChoice = '__unknown';

const ContextChoice = ({ label, value, options, labels, onChange }: { label: string; value: string; options: string[]; labels?: Record<string, string>; onChange: (value: string) => void }) => {
    const { mapping: text } = useTranslation(onboardingText);
    const id = useId();
    return (
        <div className='character-mapping__choice'>
            <label id={`${id}-label`} htmlFor={id}>{label}</label>
            <Dropdown<string | null> id={id} aria-labelledby={`${id}-label`} placeholder='' value={value === '' ? unknownChoice : value}
                onChange={next => { if (next != null) onChange(next === unknownChoice ? '' : next); }}
                options={[{ value: unknownChoice, label: text.leaveUnknown }, ...options.map(option => ({ value: option, label: labels?.[option] ?? option }))]} />
        </div>
    );
};

const MappingRow = withViewModel<CharacterMappingRowViewModel, { workspace: Guid; character: CharacterDirectoryEntry }>(
    CharacterMappingRowViewModel, ({ viewModel, props: { workspace, character } }) => {
        const { mapping: text } = useTranslation(onboardingText);
        const [command] = SetCharacterContext.use();
        return (
            <li className='character-mapping__row'>
                <p className='character-mapping__summary'><strong>{character.name} · {character.region} / {character.ruleset} · {character.faction ?? text.unknown}</strong></p>
                <div className='character-mapping__choices'>
                    {isMissing(character.region) && <ContextChoice label={text.region} value={viewModel.region} options={regions} onChange={value => { viewModel.region = value; }} />}
                    {isMissing(character.ruleset) && <ContextChoice label={text.ruleset} value={viewModel.ruleset} options={Object.keys(text.rulesetLabels)} labels={text.rulesetLabels} onChange={value => { viewModel.ruleset = value; }} />}
                    {!factions.includes(character.faction ?? '') && <ContextChoice label={text.faction} value={viewModel.faction} options={factions} onChange={value => { viewModel.faction = value; }} />}
                    <Button type='button' variant='ghost' tone='accent' className='character-mapping__save' onClick={() => void viewModel.save(workspace, character, command)} disabled={!viewModel.canSave}>{text.save}</Button>
                </div>
                {isMissing(character.ruleset) && <p className='character-mapping__secondary character-mapping__hint'>{text.rulesetOnce}</p>}
                {viewModel.status === 'failed' && <Message severity='error' text={text.failed} className='character-mapping__message' />}
                {viewModel.status === 'saved' && <p role='status' className='character-mapping__secondary'>{text.saved}</p>}
            </li>
        );
    }
);

export const CharacterMapping = ({ workspace }: { workspace?: Guid }) => {
    const { mapping: text } = useTranslation(onboardingText);
    const [roster] = CharactersInWorkspace.when(!!workspace).use(workspace ? { workspaceId: workspace } : undefined);
    const unmapped = roster.data.filter(needsCharacterMapping);
    if (!workspace) return <p className='character-mapping__secondary'>{text.chooseWorkspace}</p>;
    if (roster.isPerforming && !roster.hasData) return <p className='character-mapping__secondary'>{text.reading}</p>;
    if (!roster.isSuccess) return (
        <div role='alert'>
            <Message severity='warn' live={false} text={text.unavailable} className='character-mapping__message' />
        </div>
    );
    return unmapped.length ? (
        <ul role='list' className='character-mapping'>
            {unmapped.map(character => <MappingRow key={character.id.toString()} workspace={workspace} character={character} />)}
        </ul>
    ) : <p className='character-mapping__secondary'>{text.none}</p>;
};
