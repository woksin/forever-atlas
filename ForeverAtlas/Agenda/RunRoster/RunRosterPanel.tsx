import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { Button, Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { refusalMessages, type CommandOutcome } from '../../Design/Commands/commandFeedback';
import { useRefreshOn } from '../../Design/useRefreshOn';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { PrivatePageQueryState, usePrivatePageAnswer } from '../../Workspaces/PrivatePages/usePrivatePageAnswer';
import { usePrivatePagesChangeToken } from '../../Workspaces/PrivatePages/usePrivatePagesChangeToken';
import { AddRunSlot } from './AddingSlot/AddingSlot';
import { RunRosterInWorkspace } from './Listing/Listing';
import type { RunSheet, RunSlot } from './Listing/RunRosterBook';
import { PlanRun } from './Planning/Planning';
import { RemoveRun } from './Removing/Removing';
import { RemoveRunSlot } from './RemovingSlot/RemovingSlot';
import { ReviseRun } from './Revising/Revising';
import { ReviseRunSlot } from './RevisingSlot/RevisingSlot';
import type { RunDetails } from './RunDetails';
import { RunNeedsPanel } from './RunNeedsPanel';
import { RunDetailsForm, RunSlotForm, useSlotChoices } from './RunRosterForms';
import type { SlotDetails } from './SlotDetails';
import { runRosterText } from './runRosterText';
import { usePlannedRunDate } from './usePlannedRunDate';

const pad = (value: number) => String(value).padStart(2, '0');
const localDay = (at: Date) => `${at.getFullYear()}-${pad(at.getMonth() + 1)}-${pad(at.getDate())}`;

type Editor = { kind: 'plan'; date?: string } | { kind: 'details' } | { kind: 'slot'; slot?: RunSlot };

export const RunRosterPanel = ({ workspaceId, now }: { workspaceId: Guid; now: Date }) => {
    const text = useTranslation(runRosterText);
    const format = useMessageFormat();
    const { roles, statuses } = useSlotChoices();
    const timeZoneId = Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC';
    const [current, refresh] = RunRosterInWorkspace.use({ workspaceId, timeZoneId });
    const { answer: result, rereadFailed } = usePrivatePageAnswer(current, String(workspaceId), timeZoneId);
    useRefreshOn(usePrivatePagesChangeToken(workspaceId), () => { void refresh({ workspaceId, timeZoneId }); }, true);
    const [plan, setPlan] = PlanRun.use();
    const [revise, setRevise] = ReviseRun.use();
    const [remove, setRemove] = RemoveRun.use();
    const [addSlot, setAddSlot] = AddRunSlot.use();
    const [reviseSlot, setReviseSlot] = ReviseRunSlot.use();
    const [removeSlot, setRemoveSlot] = RemoveRunSlot.use();
    const [confirm] = useConfirmationDialog();
    const [selectedId, setSelectedId] = useState<Guid>();
    const planned = usePlannedRunDate('run-roster-title');
    const [draft, setEditor] = useState<Editor | undefined>(planned ? { kind: 'plan', date: planned } : undefined);
    const [errors, setErrors] = useState<string[]>([]);
    const [busy, setBusy] = useState(false);
    const upcoming = result.data?.upcoming ?? [];
    const recent = result.data?.recent ?? [];
    const selected = [...upcoming, ...recent].find(sheet => String(sheet.id) === String(selectedId));
    const editor = draft?.kind === 'plan' || selected ? draft : undefined;
    const today = localDay(now);
    const available = result.isReady && result.isSuccess && result.isAuthorized;
    useRefreshOn(today, () => { if (available) void refresh({ workspaceId, timeZoneId }); });

    const run = async (execute: () => Promise<CommandOutcome>, removedSheet = false) => {
        if (busy || !available) return;
        setBusy(true);
        setErrors([]);
        try {
            const outcome = await execute();
            if (!outcome.isSuccess) { setErrors(refusalMessages(outcome, text.failed)); return; }
            setEditor(undefined);
            if (removedSheet) setSelectedId(undefined);
            await refresh({ workspaceId, timeZoneId });
        } catch {
            setErrors([text.failed]);
        } finally {
            setBusy(false);
        }
    };
    const planRun = (details: RunDetails) => void run(() => {
        setPlan({ workspaceId, details });
        return plan.execute();
    });
    const reviseDetails = (sheetId: Guid, details: RunDetails) => void run(() => {
        setRevise({ workspaceId, sheetId, details });
        return revise.execute();
    });
    const saveSlot = (sheetId: Guid, details: SlotDetails, slot?: RunSlot) => void run(() => {
        if (slot) { setReviseSlot({ workspaceId, sheetId, slotId: slot.id, details }); return reviseSlot.execute(); }
        setAddSlot({ workspaceId, sheetId, details });
        return addSlot.execute();
    });
    const deleteRun = async (sheetId: Guid) => {
        if (await confirm(text.removeRun, text.confirmRemoveRun, DialogButtons.YesNo) !== DialogResult.Yes) return;
        await run(() => { setRemove({ workspaceId, sheetId }); return remove.execute(); }, true);
    };
    const deleteSlot = async (sheetId: Guid, slotId: Guid) => {
        if (await confirm(text.removeSlot, text.confirmRemoveSlot, DialogButtons.YesNo) !== DialogResult.Yes) return;
        await run(() => { setRemoveSlot({ workspaceId, sheetId, slotId }); return removeSlot.execute(); });
    };

    const dateOf = (sheet: RunSheet) => new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium', timeZone: 'UTC' })
        .format(new Date(`${sheet.details.date}T00:00:00Z`));
    const name = (sheet: RunSheet) => <><strong>{sheet.details.instance}</strong>{' · '}
        <time dateTime={sheet.details.date.toString()}>{dateOf(sheet)}</time></>;
    const list = (sheets: RunSheet[]) => <ul className='agenda-stack agenda-stack--tight'>
        {sheets.map(sheet => <li key={String(sheet.id)} className='agenda-inline'>
            <Button type='button' variant='ghost' size='small' disabled={busy || !!editor} onClick={() => {
                setSelectedId(sheet.id);
                setEditor(undefined);
                setErrors([]);
            }}>{name(sheet)}</Button>
        </li>)}
    </ul>;

    return <Surface as='section' aria-labelledby='run-roster-title' className='agenda-panel agenda-stack atlas-no-print'>
        <h2 id='run-roster-title' className='agenda-heading'>{text.heading}</h2>
        <p className='agenda-text agenda-secondary'>{text.privacy}</p>
        {!editor && <Button size='small' variant='outline' className='agenda-start' disabled={!available || busy} onClick={() => {
            setSelectedId(undefined);
            setErrors([]);
            setEditor({ kind: 'plan' });
        }}>{text.plan}</Button>}
        {errors.map((error, index) => <div key={index} role='alert'><Message severity='error' text={error} live={false} /></div>)}
        {available && editor?.kind === 'plan' && <RunDetailsForm today={editor.date ?? today} busy={busy} onSave={planRun} onCancel={() => setEditor(undefined)} />}
        <PrivatePageQueryState {...result} rereadFailed={rereadFailed} retry={() => refresh({ workspaceId, timeZoneId })} hasData={result.hasData}
            isEmpty={upcoming.length === 0} emptyMessage={text.empty}>{list(upcoming)}</PrivatePageQueryState>
        {available && recent.length > 0 && <details className='agenda-details'><summary>{text.recent}</summary>{list(recent)}</details>}
        {available && selected && <section className='agenda-stack agenda-stack--tight'>
            <h3 className='agenda-heading agenda-heading--minor'>{name(selected)}</h3>
            {selected.details.note && <p className='agenda-text'>{selected.details.note}</p>}
            {!editor && <div className='agenda-inline'>
                <Button size='small' variant='outline' disabled={busy} onClick={() => setEditor({ kind: 'details' })}>{text.revise}</Button>
                <Button size='small' variant='outline' disabled={busy} onClick={() => setEditor({ kind: 'slot' })}>{text.addSlot}</Button>
                <Button size='small' variant='ghost' disabled={busy} onClick={() => void deleteRun(selected.id)}>{text.removeRun}</Button>
            </div>}
            {editor?.kind === 'details' && <RunDetailsForm initial={selected.details} today={today} busy={busy}
                onSave={details => reviseDetails(selected.id, details)} onCancel={() => setEditor(undefined)} />}
            {editor?.kind === 'slot' && <RunSlotForm initial={editor.slot?.details} busy={busy}
                onSave={details => saveSlot(selected.id, details, editor.slot)} onCancel={() => setEditor(undefined)} />}
            {upcoming.includes(selected) && <RunNeedsPanel key={`needs-${selected.id}`} sheet={selected} date={dateOf(selected)} />}
            {selected.slots.length === 0 && <p className='agenda-text agenda-secondary'>{text.emptySlots}</p>}
            {roles.map(role => {
                const slots = selected.slots.filter(slot => slot.details.role === role.value);
                if (slots.length === 0) return null;
                return <section key={role.value} className='agenda-stack agenda-stack--tight'>
                    <h4 className='agenda-heading agenda-heading--minor'>{role.label}</h4>
                    <ul className='agenda-stack agenda-stack--tight'>
                        {slots.map(slot => <li key={String(slot.id)}>
                            <p className='agenda-text'>{slot.details.name} · {statuses.find(status => status.value === slot.details.status)?.label}</p>
                            {slot.details.bring && <p className='agenda-text agenda-secondary'>{slot.details.bring}</p>}
                            <div className='agenda-inline'>
                                <Button size='small' variant='ghost' disabled={busy || !!editor} onClick={() => setEditor({ kind: 'slot', slot })}>{text.editSlot}</Button>
                                <Button size='small' variant='ghost' disabled={busy || !!editor} onClick={() => void deleteSlot(selected.id, slot.id)}>{text.removeSlot}</Button>
                            </div>
                        </li>)}
                    </ul>
                </section>;
            })}
            <Button size='small' variant='ghost' className='agenda-start' disabled={busy} onClick={() => {
                setSelectedId(undefined);
                setEditor(undefined);
                setErrors([]);
            }}>{text.closeSheet}</Button>
        </section>}
    </Surface>;
};
