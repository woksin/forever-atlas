// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Button, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { CharacterDirectoryEntry, CharactersInWorkspace } from '../../../Characters/Roster/Directory/Directory';
import { SetCharacterContext } from './Mapping';

const regions = ['US', 'EU', 'KR', 'TW', 'CN', 'OC'];
const rulesets = ['PvE', 'PvP', 'RP', 'RP-PvP', 'Hardcore'];
const factions = ['Alliance', 'Horde'];
const isMissing = (value?: string) => value == null || value === '' || value === 'Unknown';

const ContextChoice = ({ label, value, options, onChange }: { label: string; value: string; options: string[]; onChange: (value: string) => void }) => (
    <TextField select size='small' label={label} value={value} onChange={event => onChange(event.target.value)} sx={{ minWidth: 125 }}>
        <MenuItem value=''>Leave unknown</MenuItem>
        {options.map(option => <MenuItem key={option} value={option}>{option}</MenuItem>)}
    </TextField>
);

const MappingRow = ({ workspace, character }: { workspace: Guid; character: CharacterDirectoryEntry }) => {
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
                <Typography fontWeight={700}>{character.name} · {character.region} / {character.ruleset} · {character.faction ?? 'Unknown'}</Typography>
                <Stack direction='row' gap={1.5} flexWrap='wrap'>
                    {isMissing(character.region) && <ContextChoice label='Region' value={region} options={regions} onChange={setRegion} />}
                    {isMissing(character.ruleset) && <ContextChoice label='Ruleset' value={ruleset} options={rulesets} onChange={setRuleset} />}
                    {!factions.includes(character.faction ?? '') && <ContextChoice label='Faction' value={faction} options={factions} onChange={setFaction} />}
                    <Button onClick={save} disabled={status === 'saving' || (!region && !ruleset && !faction)}>Save mapping</Button>
                </Stack>
                {status === 'failed' && <Alert severity='error'>Could not save. Check that these values are still unknown and retry.</Alert>}
                {status === 'saved' && <Typography role='status' color='text.secondary'>Mapping saved.</Typography>}
            </Stack>
        </Paper>
    );
};

export const CharacterMapping = ({ workspace }: { workspace?: Guid }) => {
    const [roster] = CharactersInWorkspace.when(!!workspace).use(workspace ? { workspaceId: workspace } : undefined);
    const unmapped = roster.data.filter(character => !character.isDemo && (isMissing(character.region) || isMissing(character.ruleset) || !factions.includes(character.faction ?? '')));
    if (!workspace) return <Typography color='text.secondary'>Choose a workspace.</Typography>;
    if (roster.isPerforming && !roster.hasData) return <Typography color='text.secondary'>Reading characters…</Typography>;
    if (!roster.isSuccess) return <Alert severity='warning'>Character mappings are unavailable.</Alert>;
    return unmapped.length ? <Stack gap={1.5}>{unmapped.map(character => <MappingRow key={character.id.toString()} workspace={workspace} character={character} />)}</Stack> :
        <Typography color='text.secondary'>No character mappings to review.</Typography>;
};
