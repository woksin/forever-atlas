import { useState, type FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Alert, Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { QueryState } from '../../Design/QueryState';
import { useCommandRunner } from '../../Design/useCommandRunner';
import { useNow } from '../useNow';
import { GuildPointKind } from './GuildPointKind';
import { GuildPointLine, guildPointEntryKey, pointKindKey, pointKinds } from './GuildPointLine';
import { GuildPointsHistory } from './Listing/Listing';
import { RecordGuildPoints } from './Recording/Recording';
import { guildPointsText } from './guildPointsText';

const GuildPointsForm = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const text = useTranslation(guildPointsText);
    const [command] = RecordGuildPoints.use();
    const runner = useCommandRunner(text.failed);
    const [guild, setGuild] = useState('');
    const [kind, setKind] = useState(GuildPointKind.dkp);
    const [amount, setAmount] = useState('');
    const value = Number(amount);
    const valid = !!guild.trim() && /^-?(?:\d+(?:\.\d{1,4})?|\.\d{1,4})$/.test(amount) && Math.abs(value) <= 1_000_000_000;
    const save = async (event: FormEvent) => {
        event.preventDefault();
        if (!valid || runner.busy) return;
        command.workspaceId = workspaceId;
        command.ownerId = characterId;
        command.balance = { ownerId: characterId, guild: guild.trim(), kind, value };
        if (await runner.run(() => command.execute())) setAmount('');
    };

    return <Stack component='form' onSubmit={event => void save(event)} spacing={1.5} className='atlas-no-print'>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5}>
            <TextField size='small' required label={text.guild} value={guild} disabled={runner.busy}
                onChange={event => setGuild(event.target.value)} slotProps={{ htmlInput: { maxLength: 96 } }} />
            <TextField select size='small' label={text.kind} value={kind} disabled={runner.busy}
                onChange={event => setKind(pointKinds.find(option => String(option) === String(event.target.value)) ?? GuildPointKind.dkp)}>
                {pointKinds.map(option => <MenuItem key={option} value={option}>{text.kinds[pointKindKey[option]]}</MenuItem>)}
            </TextField>
            <TextField size='small' required type='number' label={text.value} value={amount} disabled={runner.busy}
                onChange={event => setAmount(event.target.value)} slotProps={{ htmlInput: { min: -1_000_000_000, max: 1_000_000_000, step: 0.0001 } }} />
        </Stack>
        {runner.errors.length > 0 && <Alert severity='error'>{text.failed}</Alert>}
        <Button variant='outlined' type='submit' disabled={!valid || runner.busy} sx={{ alignSelf: 'start' }}>{text.save}</Button>
    </Stack>;
};

export const GuildPointsPanel = ({ workspaceId, characterId, canRecord }: { workspaceId: Guid; characterId: Guid; canRecord: boolean }) => {
    const text = useTranslation(guildPointsText);
    const now = useNow();
    const [result] = GuildPointsHistory.use({ workspaceId, characterId });
    return <Stack component='section' spacing={1.5}>
        <Typography component='h2' variant='h6'>{text.history}</Typography>
        <Typography variant='body2' color='text.secondary'>{text.help}</Typography>
        {canRecord && <GuildPointsForm workspaceId={workspaceId} characterId={characterId} />}
        <QueryState {...result} isEmpty={!result.data.length} emptyMessage={text.empty}>
            {result.data.map(entry => <GuildPointLine key={guildPointEntryKey(entry)} entry={entry} now={now} />)}
        </QueryState>
    </Stack>;
};
