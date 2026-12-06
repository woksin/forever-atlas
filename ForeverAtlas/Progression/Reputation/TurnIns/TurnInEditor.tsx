import { useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Box, Button, Checkbox, FormControlLabel, MenuItem, TextField, Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { formatInstant, RunError, useRun } from '../../progressionShared';
import type { TurnInRecipe } from './TurnInRecipe';
import { TurnInSamplesForFaction } from './Planning/TurnInSamples';
import { SaveReputationTurnIn } from './Saving/Saving';
import { turnInText } from './turnInText';

type Props = { workspaceId: Guid; characterId: Guid; factionId: number; recipe?: TurnInRecipe; close: () => void };
const positiveInteger = (value: string, max: number) => /^\d+$/.test(value) && Number(value) > 0 && Number(value) <= max;

export const TurnInEditor = ({ workspaceId, characterId, factionId, recipe, close }: Props) => {
    const text = useTranslation(turnInText);
    const [command] = SaveReputationTurnIn.use();
    const { busy, error, run } = useRun(close);
    const [itemKind, setItemKind] = useState(recipe?.itemName ? 'name' : 'id');
    const [item, setItem] = useState(recipe?.itemName ?? (recipe?.itemId != null ? String(recipe.itemId) : ''));
    const [count, setCount] = useState(String(recipe?.itemsPerHandIn ?? 1));
    const [method, setMethod] = useState(recipe?.observation ? 'learned' : 'typed');
    const [gain, setGain] = useState(recipe ? String(recipe.reputationPerHandIn) : '');
    const [sampleId, setSampleId] = useState<string>();
    const validItem = itemKind === 'id' ? positiveInteger(item, 2147483647) : item.trim().length > 0 && item.length <= 120;
    const validMethod = method === 'typed' ? positiveInteger(gain, 100000) : sampleId != null;
    const canSave = !busy && validItem && validMethod && positiveInteger(count, 100000);

    return (
        <Box component='form' sx={{ display: 'flex', flexDirection: 'column', gap: 1 }} onSubmit={event => {
            event.preventDefault();
            if (!canSave) return;
            command.workspaceId = workspaceId as never;
            command.characterId = characterId as never;
            command.factionId = factionId;
            command.itemId = itemKind === 'id' ? Number(item) : null as never;
            command.itemName = itemKind === 'name' ? item : null as never;
            command.itemsPerHandIn = Number(count);
            command.typedReputation = method === 'typed' ? Number(gain) : null as never;
            command.confirmedSampleId = (method === 'learned' ? sampleId : null) as never;
            void run(command);
        }}>
            <RunError error={error} />
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1 }}>
                <TextField select size='small' label={text.itemKind} value={itemKind} onChange={event => { setItemKind(event.target.value); setItem(''); }}>
                    <MenuItem value='id'>{text.itemId}</MenuItem>
                    <MenuItem value='name'>{text.itemName}</MenuItem>
                </TextField>
                <TextField size='small' label={itemKind === 'id' ? text.itemId : text.itemName} value={item} required
                    slotProps={{ htmlInput: { maxLength: itemKind === 'id' ? 10 : 120, inputMode: itemKind === 'id' ? 'numeric' : 'text' } }}
                    onChange={event => setItem(event.target.value)} />
                <TextField size='small' label={text.count} value={count} required slotProps={{ htmlInput: { inputMode: 'numeric', maxLength: 6 } }}
                    onChange={event => setCount(event.target.value)} />
                <TextField select size='small' label={text.method} value={method} onChange={event => { setMethod(event.target.value); setSampleId(undefined); }}>
                    <MenuItem value='typed'>{text.typed}</MenuItem>
                    <MenuItem value='learned'>{text.learned}</MenuItem>
                </TextField>
                {method === 'typed' && <TextField size='small' label={text.gain} value={gain} required
                    slotProps={{ htmlInput: { inputMode: 'numeric', maxLength: 6 } }} onChange={event => setGain(event.target.value)} />}
            </Box>
            {method === 'learned' && <ObservationPicker {...{ workspaceId, characterId, factionId }} onConfirm={setSampleId} />}
            <Box sx={{ display: 'flex', gap: 1 }}>
                <Button size='small' type='submit' disabled={!canSave}>{text.save}</Button>
                <Button size='small' onClick={close} disabled={busy}>{text.cancel}</Button>
            </Box>
        </Box>
    );
};

const ObservationPicker = ({ workspaceId, characterId, factionId, onConfirm }: Omit<Props, 'recipe' | 'close'> & { onConfirm: (value?: string) => void }) => {
    const text = useTranslation(turnInText);
    const locale = useLocale()?.formatLocale;
    const [result] = TurnInSamplesForFaction.use({ workspaceId, characterId, factionId });
    const [sampleKey, setSampleKey] = useState('');
    const [confirmed, setConfirmed] = useState(false);
    const samples = result.data ?? [];
    const sample = samples.find(row => row.id === sampleKey);
    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
            {samples.length === 0 ? <Typography variant='body2'>{text.noSamples}</Typography> : (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1, alignItems: 'flex-start' }}>
                    <TextField select size='small' label={text.choose} value={sample ? sampleKey : ''}
                        onChange={event => { setSampleKey(event.target.value); setConfirmed(false); onConfirm(); }}>
                        <MenuItem value=''>{text.choosePair}</MenuItem>
                        {samples.map(({ id, observation, gain }) => <MenuItem key={id} value={id}>{fillTemplate(text.observations, {
                            before: formatInstant(observation.before, undefined, locale), after: formatInstant(observation.after, undefined, locale), gain,
                        })}</MenuItem>)}
                    </TextField>
                    <FormControlLabel label={text.confirm} control={<Checkbox disabled={!sample} checked={!!sample && confirmed}
                        onChange={event => { setConfirmed(event.target.checked); onConfirm(event.target.checked ? sample?.id : undefined); }} />} />
                </Box>
            )}
        </QueryState>
    );
};
