// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useSearchParams } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Box, Button, MenuItem, TextField, Typography } from '@mui/material';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { SpacePlanForCharacter } from './Planning';
import { SpaceReadout } from './SpaceReadout';
import { spacePlanText } from './spacePlanText';

const CharacterPlan = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const text = useTranslation(spacePlanText);
    const request = { workspaceId, characterId };
    const [result, refresh] = SpacePlanForCharacter.use(request);
    const data = result.data;
    const plan = data?.workspaceId?.toString() === workspaceId.toString() && data.characterId?.toString() === characterId.toString()
        ? data : undefined;
    return <>
        <Box><Button size='small' disabled={result.isPerforming} onClick={() => { refresh(request); }}>{text.refresh}</Button></Box>
        <QueryState {...result} isEmpty={!plan} emptyMessage={text.unavailable}>
            {plan && <SpaceReadout plan={plan} />}
        </QueryState>
    </>;
};

export const SpacePlannerPanel = ({ workspaceId, characters }: {
    workspaceId: Guid; characters: readonly { characterId: Guid; name: string }[];
}) => {
    const text = useTranslation(spacePlanText);
    const [params, setParams] = useSearchParams();
    const selected = characters.find(character => character.characterId.toString() === params.get('character')) ?? characters[0];
    if (!selected) return null;
    const characterId = selected.characterId;
    return <Panel title={text.title}>
        <Typography variant='body2' color='text.secondary'>{text.note}</Typography>
        <TextField select size='small' label={text.character} value={characterId.toString()} sx={{ maxWidth: 320 }}
            onChange={event => {
                const next = new URLSearchParams(params);
                next.set('character', event.target.value);
                setParams(next);
            }}>
            {characters.map(character => <MenuItem key={character.characterId.toString()} value={character.characterId.toString()}>
                {character.name}
            </MenuItem>)}
        </TextField>
        <CharacterPlan key={characterId.toString()} workspaceId={workspaceId} characterId={characterId} />
    </Panel>;
};
