import { useEffect, useId, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { Button, Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { DateOnly, Guid } from '@cratis/fundamentals';
import { MdLockOpen, MdLockOutline } from 'react-icons/md';
import { useLocation } from 'react-router-dom';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { DiscardTimeCapsule } from './Discarding/Discarding';
import { TimeCapsulesInWorkspace } from './Listing/Listing';
import { SealTimeCapsuleForDate, SealTimeCapsuleForLevel } from './Sealing/Sealing';
import { timeCapsuleText } from './timeCapsuleText';
import './timeCapsules.css';

type Outcome = { isSuccess: boolean; validationResults?: readonly { reasonDetail?: string | null }[] | null };

export const TimeCapsulesPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(timeCapsuleText);
    const format = useMessageFormat();
    const displayDate = new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium', timeZone: 'UTC' });
    const timeZoneId = Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC';
    const [result] = TimeCapsulesInWorkspace.use({ workspaceId });
    const [directory] = CharactersInWorkspace.use({ workspaceId });
    const [sealDate, setSealDate] = SealTimeCapsuleForDate.use();
    const [sealLevel, setSealLevel] = SealTimeCapsuleForLevel.use();
    const [discard, setDiscard] = DiscardTimeCapsule.use();
    const [confirm] = useConfirmationDialog();
    const [editing, setEditing] = useState(false);
    const [note, setNote] = useState('');
    const [target, setTarget] = useState('date');
    const [date, setDate] = useState('');
    const [character, setCharacter] = useState('');
    const [level, setLevel] = useState('');
    const [busy, setBusy] = useState(false);
    const [errors, setErrors] = useState<string[]>([]);
    const errorId = useId();
    const heading = useRef<HTMLHeadingElement>(null);
    const { hash } = useLocation();
    useEffect(() => {
        if (hash === '#time-capsules') heading.current?.focus();
    }, [hash]);
    const characters = (directory.data ?? []).filter(row => !row.retiredAt);
    const capsules = result.data?.capsules ?? [];
    const rows = [...capsules.filter(row => row.isOpen), ...capsules.filter(row => !row.isOpen)];
    const ready = result.isReady && result.isSuccess && result.isAuthorized;

    const run = async (execute: () => Promise<Outcome>) => {
        if (busy) return false;
        setBusy(true);
        setErrors([]);
        try {
            const outcome = await execute();
            if (outcome.isSuccess) return true;
            const refusals: Readonly<Record<string, string>> = text.refusals;
            const messages = (outcome.validationResults ?? []).map(finding =>
                finding.reasonDetail && Object.prototype.hasOwnProperty.call(refusals, finding.reasonDetail) ? refusals[finding.reasonDetail] : text.failed);
            setErrors(messages.length ? messages : [text.failed]);
        } catch {
            setErrors([text.failed]);
        } finally {
            setBusy(false);
        }
        return false;
    };

    const close = () => {
        setEditing(false);
        setNote('');
        setDate('');
        setCharacter('');
        setLevel('');
        setTarget('date');
        setErrors([]);
        // The form that held focus is going away.
        heading.current?.focus();
    };

    const seal = async (event: FormEvent) => {
        event.preventDefault();
        if (await run(() => {
            if (target === 'date') {
                setSealDate({ workspaceId, note, opensOn: DateOnly.parse(date), timeZoneId });
                return sealDate.execute();
            }
            setSealLevel({ workspaceId, note, characterId: Guid.parse(character), level: Number(level) });
            return sealLevel.execute();
        })) close();
    };

    const remove = async (capsuleId: Guid) => {
        if (await confirm(text.confirmTitle, text.confirm, DialogButtons.YesNo) !== DialogResult.Yes) return;
        if (await run(() => { setDiscard({ workspaceId, capsuleId }); return discard.execute(); })) heading.current?.focus();
    };

    return <Surface as='section' id='time-capsules' aria-labelledby='time-capsules-heading' className='recap-section time-capsules atlas-no-print'>
        <h2 ref={heading} id='time-capsules-heading' className='recap-heading' tabIndex={-1}>{text.heading}</h2>
        <p className='recap-text'>{text.privacy}</p>
        {errors.length > 0 && <div id={errorId}><Message severity='error' text={[...new Set(errors)].join(' ')} /></div>}
        {!editing && <Button variant='outline' size='small' disabled={!ready || busy} onClick={() => { setErrors([]); setEditing(true); }}>{text.add}</Button>}
        {editing && <form onSubmit={event => void seal(event)} aria-describedby={errors.length ? errorId : undefined}>
            <fieldset disabled={busy}>
                <label>{text.note}<textarea autoFocus required maxLength={1000} rows={4} value={note} onChange={event => setNote(event.target.value)} /></label>
                <label>{text.when}<select value={target} onChange={event => setTarget(event.target.value)}>
                    <option value='date'>{text.onDate}</option><option value='level'>{text.atLevel}</option>
                </select></label>
                {target === 'date' ? <label>{text.date}<input type='date' required value={date} onChange={event => setDate(event.target.value)} /></label> : <>
                    <label>{text.character}<select required value={character} onChange={event => setCharacter(event.target.value)}>
                        <option value=''>{text.chooseCharacter}</option>
                        {characters.map(row => <option key={row.id.toString()} value={row.id.toString()}>{row.name}</option>)}
                    </select></label>
                    <label>{text.level}<input type='number' min={1} max={60} required value={level} onChange={event => setLevel(event.target.value)} /></label>
                </>}
                <div className='time-capsules__actions'>
                    <Button type='submit' size='small' disabled={busy}>{text.seal}</Button>
                    <Button type='button' size='small' variant='ghost' disabled={busy} onClick={close}>{text.cancel}</Button>
                </div>
            </fieldset>
        </form>}
        {!result.isReady ? <p role='status'>{text.loading}</p> : !ready ? <Message severity='error' text={text.failedToRead} /> : rows.length === 0 ?
            <p className='recap-text'>{text.empty}</p> : <ul>{rows.map(row => <li key={row.id.toString()} className={row.isOpen ? 'time-capsules__card time-capsules__card--open' : 'time-capsules__card'}>
                {row.isOpen ? <MdLockOpen aria-hidden className='time-capsules__lock' /> : <MdLockOutline aria-hidden className='time-capsules__lock' />}
                <strong>{row.opensOn ? format.fill(row.isOpen ? text.dateOpened : text.dateTarget, { date: displayDate.format(new Date(`${row.opensOn}T00:00:00Z`)) }) :
                    format.fill(text.levelTarget, { character: row.characterName ?? '', level: row.level ?? '' })}</strong>
                {!(row.isOpen && row.opensOn) && <p className='recap-text recap-muted'>{row.characterRemoved ? text.characterRemoved : row.isOpen ? text.opened : text.sealed}</p>}
                {row.isOpen && <p className='time-capsules__note'>{row.note}</p>}
                <Button variant='ghost' size='small' disabled={busy || editing} onClick={() => void remove(row.id)}>{text.discard}</Button>
            </li>)}</ul>}
    </Surface>;
};
