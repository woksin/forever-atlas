import { useId, useState, type FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import '../../Design/LabeledField.css';
import { QueryState } from '../../Design/QueryState';
import { itemName, type ItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { ClearSoftReserve } from './Clearing/Clearing';
import { SoftReservesForCharacter } from './Listing/Listing';
import { SetSoftReserve } from './Setting/Setting';
import { softReserveText } from './softReserveText';
import { SoftReservesPanelViewModel } from './SoftReservesPanelViewModel';
import '../agenda.css';

const utcDate = (date: string) => date ? new Date(`${date}T00:00:00Z`) : undefined;
const dayMs = 86_400_000;

export const SoftReservesPanel = withViewModel<SoftReservesPanelViewModel, { workspaceId: Guid; ownerId: Guid; names: ItemNames }>(SoftReservesPanelViewModel, ({ viewModel: runner, props: { workspaceId, ownerId, names } }) => {
    const text = useTranslation(softReserveText);
    const format = useMessageFormat();
    const [result] = SoftReservesForCharacter.use({ workspaceId, characterId: ownerId });
    const [set] = SetSoftReserve.use();
    const [clear] = ClearSoftReserve.use();
    const fieldId = useId();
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
    const busy = runner.busy;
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
        if (await runner.save(set, text.failed)) {
            setId(''); setName(''); setNote('');
        }
    };

    return <section className='agenda-stack atlas-no-print'>
        <hr className='agenda-rule' />
        <h3 className='agenda-heading agenda-heading--sub'>{text.title}</h3>
        <p className='agenda-text agenda-text--small agenda-secondary'>{text.guidance}</p>
        <QueryState {...result} hasData={result.hasData} isEmpty={!rows.length} emptyMessage={text.empty}>
            {rows.map(({ memo, seenInOwnLootAt }) => {
                const { key, raidOn, lootTool, note } = memo.details;
                return <div key={JSON.stringify(key)} className='agenda-stack agenda-stack--tight agenda-start'>
                    <p className='agenda-text'>{key.raid} — {key.itemId == null ? key.itemName : itemName(key.itemId, names)}</p>
                    <p className='agenda-text agenda-text--small'>{format.fill(text.entryDate, { date: dateText(raidOn), week: dateText(key.weekOf) })}</p>
                    {lootTool && <p className='agenda-text agenda-text--small'>{text.tool}: {lootTool}</p>}
                    {note && <p className='agenda-text agenda-text--small'>{note}</p>}
                    <div className='agenda-inline'>
                        <Tag severity='secondary' value={text.unverified} />
                        {seenInOwnLootAt && <Tag severity='success' value={text.seen} />}
                        <Button size='small' variant='ghost' disabled={busy} onClick={() => {
                            clear.workspaceId = workspaceId;
                            clear.key = key;
                            void runner.clear(clear, text.failed);
                        }}>{text.clear}</Button>
                    </div>
                </div>;
            })}
        </QueryState>
        <form onSubmit={save} className='agenda-stack'>
            <LabeledTextInput required label={text.raid} value={raid} disabled={busy} maxLength={96} onChange={setRaid} />
            <div className='agenda-fields'>
                <div className='labeled-field agenda-grow'>
                    <label htmlFor={`${fieldId}-week`}>{text.week}<span className='labeled-field__required' aria-hidden='true'> *</span></label>
                    <input id={`${fieldId}-week`} required type='date' value={week} disabled={busy} onChange={event => setWeek(event.target.value)} />
                </div>
                <div className='labeled-field agenda-grow'>
                    <label htmlFor={`${fieldId}-date`}>{text.date}<span className='labeled-field__required' aria-hidden='true'> *</span></label>
                    <input id={`${fieldId}-date`} required type='date' value={date} disabled={busy} onChange={event => setDate(event.target.value)}
                        aria-invalid={(!!week && !!date && !inWeek) || undefined} aria-describedby={week && date && !inWeek ? `${fieldId}-date-error` : undefined} />
                    {week && date && !inWeek && <small id={`${fieldId}-date-error`} className='labeled-field__error' role='alert'>{text.invalidDate}</small>}
                </div>
            </div>
            <div className='agenda-fields'>
                <LabeledTextInput className='agenda-grow' label={text.itemId} value={id} disabled={busy || !!name} onChange={setId}
                    invalid={!!id && !catalogItem} help={catalogItem?.name ?? text.idHint} inputMode='numeric' />
                <LabeledTextInput className='agenda-grow' label={text.itemName} value={name} disabled={busy || !!id} maxLength={128} onChange={setName} />
            </div>
            <LabeledTextInput label={text.tool} value={tool} disabled={busy} maxLength={64} onChange={setTool} />
            <LabeledTextInput label={text.note} value={note} disabled={busy} maxLength={160} onChange={setNote} />
            <Button type='submit' variant='solid' className='agenda-start' disabled={!valid}>{text.save}</Button>
            {runner.failed && <div role='alert'><Message severity='error' text={text.failed} live={false} /></div>}
            {runner.saved && <p role='status' className='agenda-text'>{text.saved}</p>}
        </form>
    </section>;
});
