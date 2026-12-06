import { useState, type FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Button, Checkbox, FormControlLabel, FormGroup, Stack, TextField, Typography } from '@mui/material';
import type { WatchlistGroupSummary } from '../GroupOverview/GroupOverview';
import { groupsText } from '../Groups/groupsText';
import type { WatchlistEntry } from '../Listing/Listing';

export const OrganizeWatchlistItemForm = ({ item, groups, busy, onSave }: {
    item: WatchlistEntry; groups: WatchlistGroupSummary[]; busy: boolean; onSave: (groupIds: Guid[], tags: string[]) => Promise<boolean>;
}) => {
    const text = useTranslation(groupsText);
    const [selected, setSelected] = useState(() => new Set(item.organization?.groupIds.map(id => id.toString())));
    const [tags, setTags] = useState(item.organization?.tags.join(', ') ?? '');
    const active = groups.filter(group => selected.has(group.id.toString()));
    const entries = tags.split(',').map(tag => tag.trim()).filter(Boolean);
    const invalid = active.length > 8 || entries.length > 8 || entries.some(tag => tag.length > 32)
        || new Set(entries.map(tag => tag.toLowerCase())).size !== entries.length;
    const save = (event: FormEvent) => {
        event.preventDefault();
        if (!busy && !invalid) void onSave(active.map(group => group.id), entries);
    };
    return <Stack component='form' onSubmit={save} spacing={1} alignItems='flex-start'>
        {groups.length > 0 && <FormGroup aria-label={text.groups} row>
            {groups.map(group => {
                const id = group.id.toString();
                const checked = selected.has(id);
                return <FormControlLabel key={id} label={group.name} control={<Checkbox checked={checked} disabled={busy || (!checked && active.length >= 8)}
                    onChange={() => setSelected(current => {
                        const updated = new Set(current);
                        if (checked) updated.delete(id); else updated.add(id);
                        return updated;
                    })} />} />;
            })}
        </FormGroup>}
        <TextField fullWidth size='small' label={text.tags} value={tags} onChange={event => setTags(event.target.value)} error={invalid} disabled={busy}
            slotProps={{ htmlInput: { maxLength: 270 } }} />
        <Typography variant='caption' color='text.secondary'>{text.limits}</Typography>
        <Button type='submit' disabled={busy || invalid}>{text.save}</Button>
    </Stack>;
};
