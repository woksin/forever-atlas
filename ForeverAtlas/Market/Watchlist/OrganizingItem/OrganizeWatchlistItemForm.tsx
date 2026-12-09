import { useState, type FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Button, Checkbox } from '@cratis/components/Common';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import type { WatchlistGroupSummary } from '../GroupOverview/GroupOverview';
import { groupsText } from '../Groups/groupsText';
import type { WatchlistEntry } from '../Listing/Listing';
import '../Watchlist.css';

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
    return <form onSubmit={save} className='watchlist-stack watchlist-stack--start'>
        {groups.length > 0 && <div role='group' aria-label={text.groups} className='watchlist-choices'>
            {groups.map(group => {
                const id = group.id.toString();
                const checked = selected.has(id);
                return <Checkbox key={id} label={group.name} checked={checked} disabled={busy || (!checked && active.length >= 8)}
                    onChange={() => setSelected(current => {
                        const updated = new Set(current);
                        if (checked) updated.delete(id); else updated.add(id);
                        return updated;
                    })} />;
            })}
        </div>}
        <LabeledTextInput label={text.tags} value={tags} onChange={setTags} invalid={invalid} disabled={busy} maxLength={270} />
        <small className='watchlist-hint'>{text.limits}</small>
        <Button type='submit' variant='ghost' disabled={busy || invalid}>{text.save}</Button>
    </form>;
};
