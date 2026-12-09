// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useSearchParams } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { SpacePlanForCharacter } from './Planning';
import { SpaceReadout } from './SpaceReadout';
import { spacePlanText } from './spacePlanText';
import '../../inventory.css';

const CharacterPlan = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const text = useTranslation(spacePlanText);
    const request = { workspaceId, characterId };
    const [result, refresh] = SpacePlanForCharacter.use(request);
    const data = result.isReady && result.hasData ? result.data : undefined;
    const plan = data?.workspaceId?.toString() === workspaceId.toString() && data.characterId?.toString() === characterId.toString()
        ? data : undefined;
    return <>
        <div><Button size='small' variant='ghost' disabled={result.isPerforming} onClick={() => { refresh(request); }}>{text.refresh}</Button></div>
        <QueryState {...result} hasData={result.hasData} isEmpty={!plan} emptyMessage={text.unavailable}>
            {plan && <SpaceReadout plan={plan} />}
        </QueryState>
    </>;
};

export const SpacePlannerPanel = ({ workspaceId, characters }: {
    workspaceId: Guid; characters: readonly { characterId: Guid; name: string }[];
}) => {
    const text = useTranslation(spacePlanText);
    const selectId = useId();
    const [params, setParams] = useSearchParams();
    const selected = characters.find(character => character.characterId.toString() === params.get('character')) ?? characters[0];
    if (!selected) return null;
    const characterId = selected.characterId;
    return <Panel title={text.title}>
        <p className='inventory-body inventory-secondary'>{text.note}</p>
        <div className='inventory-field inventory-field--select'>
            <label className='inventory-field__label' id={`${selectId}-label`} htmlFor={selectId}>{text.character}</label>
            <Dropdown<string | null> id={selectId} aria-labelledby={`${selectId}-label`} placeholder=''
                value={characterId.toString()}
                options={characters.map(character => ({ value: character.characterId.toString(), label: character.name }))}
                onChange={value => {
                    if (value == null) return;
                    const next = new URLSearchParams(params);
                    next.set('character', value);
                    setParams(next);
                }} />
        </div>
        <CharacterPlan key={characterId.toString()} workspaceId={workspaceId} characterId={characterId} />
    </Panel>;
};
