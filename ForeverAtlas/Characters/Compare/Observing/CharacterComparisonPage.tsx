// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Link, useSearchParams } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Alert, Button, Chip, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { useEquipmentWarnings } from '../../../Settings/EquipmentWarnings/useEquipmentWarnings';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CharactersInWorkspace } from '../../Roster/Directory/Directory';
import { ComparisonForCharacters, type CharacterComparison } from './Observing';
import { ComparisonTable } from './ComparisonTable';
import { RoleWhatIf } from './RoleWhatIf';
import { characterComparisonText } from './characterComparisonText';

export const characterComparisonPath = '/characters/compare';
const selectionKey = 'character';
const maximumSelection = 4;

type LabelOf = (character: Pick<CharacterComparison, 'name' | 'class' | 'region' | 'ruleset' | 'isDemo'>) => string;

export const CharacterComparisonLink = ({ workspaceId }: { workspaceId: Guid }) => {
    const { title } = useTranslation(characterComparisonText);
    return <Button component={Link} to={`${characterComparisonPath}?workspace=${workspaceId.toString()}`} sx={{ alignSelf: 'flex-start' }}>{title}</Button>;
};

const ComparisonResults = ({ workspaceId, ids, labelOf }: { workspaceId: Guid; ids: string[]; labelOf: LabelOf }) => {
    const text = useTranslation(characterComparisonText);
    const [result] = ComparisonForCharacters.use({ workspaceId, characterIds: ids.join(',') });
    const { query, policy } = useEquipmentWarnings(workspaceId);
    const rows = new Map((result.data ?? []).filter(character => character.workspaceId.toString() === workspaceId.toString())
        .map(character => [character.id.toString(), character]));
    const ordered = ids.flatMap(id => { const row = rows.get(id); return row ? [row] : []; });
    const isComplete = ordered.length === ids.length;
    return <QueryState {...result} isEmpty={!isComplete} emptyMessage={text.unavailable}>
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
    const canAdd = ids.length < maximumSelection && ids.length < options.length;
    const select = (nextIds: string[]) => {
        const next = new URLSearchParams(params);
        next.set('workspace', workspace);
        next.delete(selectionKey);
        nextIds.forEach(id => next.append(selectionKey, id));
        setParams(next);
    };

    return <QueryState {...directory} isEmpty={options.length < 2} emptyMessage={text.tooFew}>
        {requested.length !== ids.length && <Alert severity='warning'>{text.unavailable}</Alert>}
        <Stack spacing={1}>
            {canAdd && <TextField select size='small' label={text.addCharacter} value='' onChange={event => select([...ids, event.target.value])}
                sx={{ width: { xs: '100%', sm: 320 } }}>
                {options.filter(option => !ids.includes(option.id)).map(option => <MenuItem key={option.id} value={option.id} sx={{ whiteSpace: 'normal' }}>{option.label}</MenuItem>)}
            </TextField>}
            <Stack direction='row' flexWrap='wrap' gap={1} role='group' aria-label={text.selection}>
                {ids.flatMap(id => {
                    const option = options.find(item => item.id === id);
                    return option ? [<Chip key={id} label={option.label} aria-label={format.fill(text.remove, { name: option.label })}
                        onDelete={() => select(ids.filter(value => value !== id))} sx={{ maxWidth: '100%' }} />] : [];
                })}
            </Stack>
            {ids.length === maximumSelection && <Typography role='status' color='text.secondary'>{text.limit}</Typography>}
        </Stack>
        {ids.length >= 2 ? <ComparisonResults key={ids.join(',')} workspaceId={workspaceId} ids={ids} labelOf={labelOf} />
            : <Typography role='status' color='text.secondary'>{text.pickTwo}</Typography>}
    </QueryState>;
};

export const CharacterComparisonPage = () => {
    const text = useTranslation(characterComparisonText);
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const back = selected ? `/characters?workspace=${selected.id.toString()}` : '/characters';
    return <Stack component='section' spacing={2} sx={{ minWidth: 0 }}>
        <Button component={Link} to={back} sx={{ alignSelf: 'flex-start' }}>{text.back}</Button>
        <Typography component='h1' variant='h1'>{text.title}</Typography>
        <Typography color='text.secondary'>{text.intro}</Typography>
        <QueryState isPerforming={isLoading} hasData={!!selected} isAuthorized isSuccess={!isFailed} isEmpty={!selected} emptyMessage={text.noWorkspace}>
            {selected && <ComparisonSelection key={selected.id.toString()} workspaceId={selected.id} />}
        </QueryState>
    </Stack>;
};
