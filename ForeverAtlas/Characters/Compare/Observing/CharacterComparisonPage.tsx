// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useSearchParams } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Chip, Message } from '@cratis/components/Display';
import { Dropdown } from '@cratis/components/Dropdown';
import { useId } from 'react';
import { AtlasLinkButton } from '../../../Design/AtlasLink';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { useEquipmentWarnings } from '../../../Settings/EquipmentWarnings/useEquipmentWarnings';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CharactersInWorkspace } from '../../Roster/Directory/Directory';
import { ComparisonForCharacters, type CharacterComparison } from './Observing';
import { ComparisonTable } from './ComparisonTable';
import { RoleWhatIf } from './RoleWhatIf';
import { characterComparisonText } from './characterComparisonText';
import './CharacterComparison.css';

export const characterComparisonPath = '/characters/compare';
const selectionKey = 'character';
const maximumSelection = 4;

type LabelOf = (character: Pick<CharacterComparison, 'name' | 'class' | 'region' | 'ruleset' | 'isDemo'>) => string;

export const CharacterComparisonLink = ({ workspaceId }: { workspaceId: Guid }) => {
    const { title } = useTranslation(characterComparisonText);
    return <AtlasLinkButton to={`${characterComparisonPath}?workspace=${workspaceId.toString()}`} variant='ghost' style={{ alignSelf: 'flex-start' }}>{title}</AtlasLinkButton>;
};

const ComparisonResults = ({ workspaceId, ids, labelOf }: { workspaceId: Guid; ids: string[]; labelOf: LabelOf }) => {
    const text = useTranslation(characterComparisonText);
    const [result] = ComparisonForCharacters.use({ workspaceId, characterIds: ids.join(',') });
    const { query, policy } = useEquipmentWarnings(workspaceId);
    const rows = new Map((result.data ?? []).filter(character => character.workspaceId.toString() === workspaceId.toString())
        .map(character => [character.id.toString(), character]));
    const ordered = ids.flatMap(id => { const row = rows.get(id); return row ? [row] : []; });
    const isComplete = ordered.length === ids.length;
    return <QueryState {...result} hasData={result.hasData} isEmpty={!isComplete} emptyMessage={text.unavailable}>
        {isComplete && <>
            <ComparisonTable characters={ordered} labelOf={labelOf} policy={query.isSuccess && query.isAuthorized ? policy : undefined} />
            <RoleWhatIf characters={ordered} labelOf={labelOf} />
        </>}
    </QueryState>;
};

const ComparisonSelection = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(characterComparisonText);
    const format = useMessageFormat();
    const [params, setParams] = useSearchParams();
    const [directory] = CharactersInWorkspace.use({ workspaceId });
    const workspace = workspaceId.toString();
    const labelOf: LabelOf = character => {
        const context = [character.class, character.ruleset, character.region]
            .filter(value => value && value.toLowerCase() !== 'unknown');
        if (character.isDemo) context.push(text.demo);
        return context.length ? format.fill(text.option, { name: character.name, context: context.join(' · ') }) : character.name;
    };
    const options = (directory.data ?? []).filter(character => character.workspaceId.toString() === workspace && !character.retiredAt && !character.isLinkedAlias)
        .map(character => ({ id: character.id.toString(), label: labelOf(character) }))
        .sort((first, second) => first.label.localeCompare(second.label, format.locale) || first.id.localeCompare(second.id));
    const requested = params.getAll(selectionKey).map(id => id.toLowerCase());
    const ids = [...new Set(requested.filter(id => options.some(option => option.id === id)))].slice(0, maximumSelection);
    const addId = useId();
    const canAdd = ids.length < maximumSelection && ids.length < options.length;
    const select = (nextIds: string[]) => {
        const next = new URLSearchParams(params);
        next.set('workspace', workspace);
        next.delete(selectionKey);
        nextIds.forEach(id => next.append(selectionKey, id));
        setParams(next);
    };

    return <QueryState {...directory} hasData={directory.hasData} isEmpty={options.length < 2} emptyMessage={text.tooFew}>
        {requested.length !== ids.length && <div role='alert'><Message severity='warn' text={text.unavailable} live={false} /></div>}
        <div className='character-comparison__selection'>
            {canAdd && <div className='character-comparison__add'>
                <label id={`${addId}-label`} htmlFor={addId}>{text.addCharacter}</label>
                <Dropdown<string | null> id={addId} aria-labelledby={`${addId}-label`} placeholder='' value={null}
                    onChange={value => { if (value != null) select([...ids, value]); }}
                    options={options.filter(option => !ids.includes(option.id)).map(option => ({ value: option.id, label: option.label }))} />
            </div>}
            <div className='character-comparison__chips' role='group' aria-label={text.selection}>
                {ids.flatMap(id => {
                    const option = options.find(item => item.id === id);
                    return option ? [<Chip key={id} label={option.label} removable removeAriaLabel={format.fill(text.remove, { name: option.label })}
                        onRemove={() => select(ids.filter(value => value !== id))} />] : [];
                })}
            </div>
            {ids.length === maximumSelection && <p role='status' className='character-comparison__status'>{text.limit}</p>}
        </div>
        {ids.length >= 2 ? <ComparisonResults key={ids.join(',')} workspaceId={workspaceId} ids={ids} labelOf={labelOf} />
            : <p role='status' className='character-comparison__status'>{text.pickTwo}</p>}
    </QueryState>;
};

export const CharacterComparisonPage = () => {
    const text = useTranslation(characterComparisonText);
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const back = selected ? `/characters?workspace=${selected.id.toString()}` : '/characters';
    return <section className='character-comparison'>
        <AtlasLinkButton to={back} variant='ghost' style={{ alignSelf: 'flex-start' }}>{text.back}</AtlasLinkButton>
        <h1 className='character-comparison__title'>{text.title}</h1>
        <p className='character-comparison__note'>{text.intro}</p>
        <QueryState isReady isPerforming={isLoading} hasData={!!selected} isAuthorized isSuccess={!isFailed} isEmpty={!selected} emptyMessage={text.noWorkspace}>
            {selected && <ComparisonSelection key={selected.id.toString()} workspaceId={selected.id} />}
        </QueryState>
    </section>;
};
