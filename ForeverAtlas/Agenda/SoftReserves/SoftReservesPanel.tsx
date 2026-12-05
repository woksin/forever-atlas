import { useState, type FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Alert, Button, Chip, Divider, Stack, TextField, Typography } from '@mui/material';
import { QueryState } from '../../Design/QueryState';
import { useCommandRunner } from '../../Design/useCommandRunner';
import { itemName, type ItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { ClearSoftReserve } from './Clearing/Clearing';
import { SoftReservesForCharacter } from './Listing/Listing';
import { SetSoftReserve } from './Setting/Setting';
import { softReserveText } from './softReserveText';

const utcDate = (date: string) => date ? new Date(`${date}T00:00:00Z`) : undefined;
const dayMs = 86_400_000;

export const SoftReservesPanel = ({ workspaceId, ownerId, names }: { workspaceId: Guid; ownerId: Guid; names: ItemNames }) => {
    const text = useTranslation(softReserveText);
    const format = useMessageFormat();
    const [result] = SoftReservesForCharacter.use({ workspaceId, characterId: ownerId });
    const [set] = SetSoftReserve.use();
    const [clear] = ClearSoftReserve.use();
    const saveRunner = useCommandRunner(text.failed);
    const clearRunner = useCommandRunner(text.failed);
    const [raid, setRaid] = useState('');
    const [week, setWeek] = useState('');
    const [date, setDate] = useState('');
    const [id, setId] = useState('');
    const [name, setName] = useState('');
    const [note, setNote] = useState('');
    const [tool, setTool] = useState('');
    const weekOf = utcDate(week);
    const raidOn = utcDate(date);
    const elapsed = weekOf && raidOn ? raidOn.getTime() - weekOf.getTime() : NaN;
    const inWeek = elapsed >= 0 && elapsed < 7 * dayMs;
    const catalogItem = /^\d+$/.test(id) ? names.get(Number(id)) : undefined;
    const busy = saveRunner.busy || clearRunner.busy;
    const valid = !busy && raid.trim() && inWeek && (id ? !!catalogItem : !!name.trim());
    const rows = result.data.filter(row => row.memo.details.key.ownerId.toString() === ownerId.toString());
    const dateText = (value: Date) => new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium', timeZone: 'UTC' }).format(new Date(value));

    const save = async (event: FormEvent) => {
        event.preventDefault();
        if (!valid || !weekOf || !raidOn) return;
        set.workspaceId = workspaceId;
        set.ownerId = ownerId;
        set.details = {
            key: { ownerId, raid, weekOf, itemId: id ? Number(id) : undefined, itemName: id ? undefined : name },
            raidOn, note: note.trim() || undefined, lootTool: tool.trim() || undefined,
        };
        if (await saveRunner.run(() => set.execute())) {
            setId(''); setName(''); setNote('');
        }
    };

    return <Stack component='section' spacing={1.5} className='atlas-no-print'>
        <Divider />
        <Typography component='h3' variant='h6'>{text.title}</Typography>
        <Typography variant='body2' color='text.secondary'>{text.guidance}</Typography>
        <QueryState {...result} isEmpty={!rows.length} emptyMessage={text.empty}>
            {rows.map(({ memo, seenInOwnLootAt }) => {
                const { key, raidOn, lootTool, note } = memo.details;
                return <Stack key={JSON.stringify(key)} spacing={0.5} alignItems='flex-start'>
                    <Typography variant='body1'>{key.raid} — {key.itemId == null ? key.itemName : itemName(key.itemId, names)}</Typography>
                    <Typography variant='body2'>{format.fill(text.entryDate, { date: dateText(raidOn), week: dateText(key.weekOf) })}</Typography>
                    {lootTool && <Typography variant='body2'>{text.tool}: {lootTool}</Typography>}
                    {note && <Typography variant='body2'>{note}</Typography>}
                    <Stack direction='row' spacing={1} alignItems='center'>
                        <Chip size='small' label={text.unverified} />
                        {seenInOwnLootAt && <Chip size='small' color='success' label={text.seen} />}
                        <Button size='small' disabled={busy} onClick={() => {
                            clear.workspaceId = workspaceId;
                            clear.key = key;
                            void clearRunner.run(() => clear.execute());
                        }}>{text.clear}</Button>
                    </Stack>
                </Stack>;
            })}
        </QueryState>
        <Stack component='form' onSubmit={save} spacing={1.5}>
            <TextField size='small' required label={text.raid} value={raid} disabled={busy}
                onChange={event => setRaid(event.target.value)} slotProps={{ htmlInput: { maxLength: 96 } }} />
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5}>
                <TextField size='small' required fullWidth type='date' label={text.week} value={week} disabled={busy}
                    onChange={event => setWeek(event.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
                <TextField size='small' required fullWidth type='date' label={text.date} value={date} disabled={busy}
                    onChange={event => setDate(event.target.value)} slotProps={{ inputLabel: { shrink: true } }}
                    error={!!week && !!date && !inWeek} helperText={week && date && !inWeek ? text.invalidDate : undefined} />
            </Stack>
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5}>
                <TextField size='small' fullWidth label={text.itemId} value={id} disabled={busy || !!name}
                    onChange={event => setId(event.target.value)} error={!!id && !catalogItem}
                    helperText={catalogItem?.name ?? text.idHint} slotProps={{ htmlInput: { inputMode: 'numeric' } }} />
                <TextField size='small' fullWidth label={text.itemName} value={name} disabled={busy || !!id}
                    onChange={event => setName(event.target.value)} slotProps={{ htmlInput: { maxLength: 128 } }} />
            </Stack>
            <TextField size='small' label={text.tool} value={tool} disabled={busy}
                onChange={event => setTool(event.target.value)} slotProps={{ htmlInput: { maxLength: 64 } }} />
            <TextField size='small' label={text.note} value={note} disabled={busy}
                onChange={event => setNote(event.target.value)} slotProps={{ htmlInput: { maxLength: 160 } }} />
            <Button type='submit' variant='contained' sx={{ alignSelf: 'flex-start' }} disabled={!valid}>{text.save}</Button>
            {(saveRunner.errors.length > 0 || clearRunner.errors.length > 0) && <Alert severity='error'>{text.failed}</Alert>}
            {saveRunner.succeeded && <Typography role='status'>{text.saved}</Typography>}
        </Stack>
    </Stack>;
};
