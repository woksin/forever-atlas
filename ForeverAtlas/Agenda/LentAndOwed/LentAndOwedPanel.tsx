import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { DateOnly, type Guid } from '@cratis/fundamentals';
import { Button, Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { refusalMessages, type CommandOutcome } from '../../Design/Commands/commandFeedback';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { useRefreshOn } from '../../Design/useRefreshOn';
import { PrivatePageQueryState, usePrivatePageAnswer } from '../../Workspaces/PrivatePages/usePrivatePageAnswer';
import { usePrivatePagesChangeToken } from '../../Workspaces/PrivatePages/usePrivatePagesChangeToken';
import { CloseLentAndOwed } from './Closing/Closing';
import { LentAndOwedInWorkspace } from './Listing/Listing';
import type { LentAndOwedEntry } from './Listing/LentAndOwedEntry';
import { RecordLentAndOwed } from './Recording/Recording';
import { RemoveLentAndOwed } from './Removing/Removing';
import { ReopenLentAndOwed } from './Reopening/Reopening';
import { ReviseLentAndOwed } from './Revising/Revising';
import { LoanResolution } from './LoanResolution';
import type { LentAndOwedTerms } from './LentAndOwedTerms';
import { LentAndOwedForm } from './LentAndOwedForm';
import { LentAndOwedLine } from './LentAndOwedLine';
import { lentAndOwedText } from './lentAndOwedText';

const dayMs = 86400000;
const elapsedDays = (now: Date, then: Date) => Math.floor((now.getTime() - new Date(then).getTime()) / dayMs);

export const LentAndOwedPanel = ({ workspaceId, now }: { workspaceId: Guid; now: Date }) => {
    const text = useTranslation(lentAndOwedText);
    const timeZoneId = Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC';
    const [current, refresh] = LentAndOwedInWorkspace.use({ workspaceId, timeZoneId });
    const { answer: result, rereadFailed } = usePrivatePageAnswer(current, String(workspaceId), timeZoneId);
    useRefreshOn(usePrivatePagesChangeToken(workspaceId), () => { void refresh({ workspaceId, timeZoneId }); }, true);
    const [record, setRecord] = RecordLentAndOwed.use();
    const [revise, setRevise] = ReviseLentAndOwed.use();
    const [close, setClose] = CloseLentAndOwed.use();
    const [reopen, setReopen] = ReopenLentAndOwed.use();
    const [remove, setRemove] = RemoveLentAndOwed.use();
    const [confirm] = useConfirmationDialog();
    const [editor, setEditor] = useState<LentAndOwedEntry | 'new'>();
    const [closing, setClosing] = useState<LentAndOwedEntry>();
    const [resolution, setResolution] = useState(LoanResolution.returned);
    const [busy, setBusy] = useState(false);
    const [errors, setErrors] = useState<string[]>([]);
    const open = result.data?.open ?? [];
    const closed = result.data?.closed ?? [];
    const day = DateOnly.fromDate(now).toString();
    const expired = closed.some(entry => entry.closedAt != null && elapsedDays(now, entry.closedAt) >= 90);
    useRefreshOn(`${day}:${expired}`, () => { if (result.isReady && result.isSuccess) void refresh({ workspaceId, timeZoneId }); });

    const run = async (execute: () => Promise<CommandOutcome>) => {
        if (busy) return;
        setBusy(true);
        setErrors([]);
        try {
            const outcome = await execute();
            if (!outcome.isSuccess) { setErrors(refusalMessages(outcome, text.failed)); return; }
            setEditor(undefined);
            setClosing(undefined);
            await refresh({ workspaceId, timeZoneId });
        } catch {
            setErrors([text.failed]);
        } finally {
            setBusy(false);
        }
    };

    const save = (terms: LentAndOwedTerms) => void run(() => {
        if (!editor || editor === 'new') { setRecord({ workspaceId, terms }); return record.execute(); }
        setRevise({ workspaceId, entryId: editor.id, terms });
        return revise.execute();
    });
    const removeEntry = async (entryId: Guid) => {
        if (await confirm(text.confirmRemoveTitle, text.confirmRemove, DialogButtons.YesNo) !== DialogResult.Yes) return;
        await run(() => { setRemove({ workspaceId, entryId }); return remove.execute(); });
    };
    const controls = (entry: LentAndOwedEntry) => <div className='agenda-inline'>
        <Button size='small' variant='ghost' disabled={busy || !!editor || !!closing} onClick={() => setEditor(entry)}>{text.edit}</Button>
        {entry.closedAt == null ? <Button size='small' variant='outline' disabled={busy || !!editor || !!closing} onClick={() => {
            setResolution(LoanResolution.returned);
            setClosing(entry);
        }}>{text.close}</Button>
            : <Button size='small' variant='outline' disabled={busy || !!editor || !!closing} onClick={() => void run(() => {
                setReopen({ workspaceId, entryId: entry.id });
                return reopen.execute();
            })}>{text.reopen}</Button>}
        <Button size='small' variant='ghost' disabled={busy || !!editor || !!closing} onClick={() => void removeEntry(entry.id)}>{text.remove}</Button>
    </div>;

    return <Surface as='section' aria-labelledby='lent-and-owed-title' className='agenda-panel agenda-stack atlas-no-print'>
        <h2 id='lent-and-owed-title' className='agenda-heading'>{text.heading}</h2>
        <p className='agenda-text agenda-secondary'>{text.privacy}</p>
        {!editor && !closing && <Button size='small' variant='outline' className='agenda-start' disabled={busy || !result.isReady || !result.isSuccess || !result.isAuthorized}
            onClick={() => setEditor('new')}>{text.add}</Button>}
        {result.isAuthorized && editor && <LentAndOwedForm initial={editor === 'new' ? undefined : editor.terms} busy={busy} onSave={save} onCancel={() => setEditor(undefined)} />}
        {result.isAuthorized && closing && <div className='agenda-stack agenda-stack--tight'>
            <LentAndOwedLine entry={closing} />
            <LabeledDropdown label={text.resolution} value={resolution} onChange={setResolution} options={[
                { value: LoanResolution.returned, label: text.returned }, { value: LoanResolution.forgiven, label: text.forgiven },
                { value: LoanResolution.writtenOff, label: text.writtenOff },
            ]} />
            <div className='agenda-inline'>
                <Button size='small' disabled={busy} onClick={() => void run(() => {
                    setClose({ workspaceId, entryId: closing.id, resolution });
                    return close.execute();
                })}>{text.close}</Button>
                <Button size='small' variant='ghost' disabled={busy} onClick={() => setClosing(undefined)}>{text.cancel}</Button>
            </div>
        </div>}
        {errors.map((error, index) => <div key={index} role='alert'><Message severity='error' text={error} live={false} /></div>)}
        <PrivatePageQueryState {...result} rereadFailed={rereadFailed} retry={() => refresh({ workspaceId, timeZoneId })} hasData={result.hasData} isEmpty={open.length === 0} emptyMessage={text.empty}>
            {open.map(row => <div key={String(row.entry.id)} className='agenda-stack agenda-stack--tight'>
                <LentAndOwedLine entry={row.entry} row={row} />
                {controls(row.entry)}
            </div>)}
        </PrivatePageQueryState>
        {result.isSuccess && result.isAuthorized && closed.length > 0 && <details className='agenda-details'>
            <summary>{text.closed}</summary>
            {closed.map(entry => <div key={String(entry.id)} className='agenda-stack agenda-stack--tight'>
                <LentAndOwedLine entry={entry} />
                {controls(entry)}
            </div>)}
        </details>}
    </Surface>;
};
