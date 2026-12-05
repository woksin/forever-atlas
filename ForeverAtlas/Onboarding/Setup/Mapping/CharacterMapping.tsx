// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Button, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { onboardingText } from '../../onboardingText';
import { CharacterDirectoryEntry, CharactersInWorkspace } from '../../../Characters/Roster/Directory/Directory';
import { SetCharacterContext } from './Mapping';
import { characterFactions as factions, isMissingContext as isMissing, needsCharacterMapping } from './needsCharacterMapping';

const regions = ['US', 'EU', 'KR', 'TW', 'CN', 'OC'];

const ContextChoice = ({ label, value, options, labels, onChange }: { label: string; value: string; options: string[]; labels?: Record<string, string>; onChange: (value: string) => void }) => {
    const { mapping: text } = useTranslation(onboardingText);
    return (
    <TextField select size='small' label={label} value={value} onChange={event => onChange(event.target.value)} sx={{ minWidth: 125 }}>
        <MenuItem value=''>{text.leaveUnknown}</MenuItem>
        {options.map(option => <MenuItem key={option} value={option}>{labels?.[option] ?? option}</MenuItem>)}
    </TextField>
    );
};

const MappingRow = ({ workspace, character }: { workspace: Guid; character: CharacterDirectoryEntry }) => {
    const { mapping: text } = useTranslation(onboardingText);
    const [command] = SetCharacterContext.use();
    const [region, setRegion] = useState('');
    const [ruleset, setRuleset] = useState('');
    const [faction, setFaction] = useState('');
    const [status, setStatus] = useState<'idle' | 'saving' | 'failed' | 'saved'>('idle');
    const save = async () => {
        setStatus('saving');
        command.characterId = character.id;
        command.workspaceId = workspace;
        const properties = {
            region: isMissing(character.region) && region ? region : undefined,
            ruleset: isMissing(character.ruleset) && ruleset ? ruleset : undefined,
            faction: !factions.includes(character.faction ?? '') && faction ? faction : undefined,
        };
        command.region = properties.region!;
        command.ruleset = properties.ruleset!;
        command.faction = properties.faction!;
        try {
            setStatus((await command.execute()).isSuccess ? 'saved' : 'failed');
            setRegion(''); setRuleset(''); setFaction('');
        } catch { setStatus('failed'); }
    };
    return (
        <Paper variant='outlined' sx={{ p: 1.5 }}>
            <Stack gap={1.5}>
                <Typography fontWeight={700}>{character.name} · {character.region} / {character.ruleset} · {character.faction ?? text.unknown}</Typography>
                <Stack direction='row' gap={1.5} flexWrap='wrap'>
                    {isMissing(character.region) && <ContextChoice label={text.region} value={region} options={regions} onChange={setRegion} />}
                    {isMissing(character.ruleset) && <ContextChoice label={text.ruleset} value={ruleset} options={Object.keys(text.rulesetLabels)} labels={text.rulesetLabels} onChange={setRuleset} />}
                    {!factions.includes(character.faction ?? '') && <ContextChoice label={text.faction} value={faction} options={factions} onChange={setFaction} />}
                    <Button onClick={save} disabled={status === 'saving' || (!region && !ruleset && !faction)}>{text.save}</Button>
                </Stack>
                {isMissing(character.ruleset) && <Typography variant='body2' color='text.secondary'>{text.rulesetOnce}</Typography>}
                {status === 'failed' && <Alert severity='error'>{text.failed}</Alert>}
                {status === 'saved' && <Typography role='status' color='text.secondary'>{text.saved}</Typography>}
            </Stack>
        </Paper>
    );
};

export const CharacterMapping = ({ workspace }: { workspace?: Guid }) => {
    const { mapping: text } = useTranslation(onboardingText);
    const [roster] = CharactersInWorkspace.when(!!workspace).use(workspace ? { workspaceId: workspace } : undefined);
    const unmapped = roster.data.filter(needsCharacterMapping);
    if (!workspace) return <Typography color='text.secondary'>{text.chooseWorkspace}</Typography>;
    if (roster.isPerforming && !roster.hasData) return <Typography color='text.secondary'>{text.reading}</Typography>;
    if (!roster.isSuccess) return <Alert severity='warning'>{text.unavailable}</Alert>;
    return unmapped.length ? <Stack gap={1.5}>{unmapped.map(character => <MappingRow key={character.id.toString()} workspace={workspace} character={character} />)}</Stack> :
        <Typography color='text.secondary'>{text.none}</Typography>;
};
