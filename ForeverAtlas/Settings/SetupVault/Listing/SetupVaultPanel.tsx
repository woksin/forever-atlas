// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, TextArea } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { AddonSetupDetails, AddonSetupEntry, addons, setupVaultRequest } from './setupVaultApi';
import { setupVaultText } from './setupVaultText';
import './SetupVaultPanel.css';

const maximumStringBytes = 64 * 1024;
const newEntry = (): AddonSetupEntry => ({ id: crypto.randomUUID(), revision: null, details: { name: '', addon: 'WeakAuras' } });

type SetupStringFieldProps = { value?: string; onPasteString?: (value?: string) => void };

// Even during editing, the opaque string is a read-only control. Pasting replaces it without interpreting it.
const SetupStringField = ({ value, onPasteString }: SetupStringFieldProps) => {
    const text = useTranslation(setupVaultText);
    const [feedback, setFeedback] = useState('');
    const fieldId = useId();
    const paste = (next: string) => {
        if (!next || next.length > maximumStringBytes || new TextEncoder().encode(next).length > maximumStringBytes) {
            setFeedback(text.pasteFailed);
            return;
        }
        onPasteString?.(next);
        setFeedback('');
    };
    const fromClipboard = async () => {
        try { paste(await navigator.clipboard.readText()); }
        catch { setFeedback(text.pasteFailed); }
    };
    const copy = async () => {
        if (!value) return;
        try { await navigator.clipboard.writeText(value); setFeedback(text.copied); }
        catch { setFeedback(text.copyFailed); }
    };
    return (
        <div className='setup-vault__string'>
            <div className='setup-vault__field'>
                <label htmlFor={fieldId}>{text.importString}</label>
                <TextArea id={fieldId} className='setup-vault__mono' value={value ?? ''} rows={3} readOnly spellCheck={false} autoComplete='off'
                    aria-describedby={onPasteString ? `${fieldId}-help` : undefined}
                    onPaste={onPasteString ? event => { event.preventDefault(); paste(event.clipboardData.getData('text/plain')); } : undefined} />
                {onPasteString && <small id={`${fieldId}-help`} className='setup-vault__help'>{text.pasteHint}</small>}
            </div>
            <div className='setup-vault__row'>
                <Button size='small' variant='ghost' onClick={copy} disabled={!value} label={text.copyString} />
                {onPasteString && <>
                    <Button size='small' variant='ghost' onClick={fromClipboard} label={text.paste} />
                    <Button size='small' variant='ghost' disabled={!value} onClick={() => { onPasteString(undefined); setFeedback(''); }} label={text.clear} />
                </>}
            </div>
            <p className='setup-vault__status' role='status'>{feedback}</p>
        </div>
    );
};

const NotesField = ({ label, value, onChange }: { label: string; value: string; onChange: (value: string) => void }) => {
    const id = useId();
    return <div className='setup-vault__field'>
        <label htmlFor={id}>{label}</label>
        <TextArea id={id} value={value} rows={3} maxLength={500} onChange={onChange} />
    </div>;
};

type EditorProps = { entry: AddonSetupEntry; busy: boolean; onCancel: () => void; onSave: (entry: AddonSetupEntry) => void };

const SetupEditor = ({ entry, busy, onCancel, onSave }: EditorProps) => {
    const text = useTranslation(setupVaultText);
    const [details, setDetails] = useState(entry.details);
    const set = (field: keyof AddonSetupDetails, value?: string) => setDetails(current => ({ ...current, [field]: value }));
    return (
        <form onSubmit={event => { event.preventDefault(); onSave({ ...entry, details }); }}>
            <div className='setup-vault__editor'>
                <LabeledTextInput label={text.name} value={details.name} onChange={value => set('name', value)} required maxLength={100} />
                <LabeledDropdown label={text.addon} value={details.addon} onChange={value => set('addon', value)}
                    options={addons.map(addon => ({ value: addon, label: addon }))} />
                {(['classTag', 'roleTag', 'profileName'] as const).map(field => (
                    <LabeledTextInput key={field} label={text[field]} value={details[field] ?? ''}
                        maxLength={field === 'profileName' ? 100 : 32} onChange={value => set(field, value)} />
                ))}
                <NotesField label={text.notes} value={details.notes ?? ''} onChange={value => set('notes', value)} />
                <SetupStringField value={details.importString} onPasteString={value => set('importString', value)} />
                <div className='setup-vault__row'>
                    <Button type='submit' disabled={busy || !details.name.trim() || !(details.profileName?.trim() || details.importString)} label={text.save} />
                    <Button variant='ghost' disabled={busy} onClick={onCancel} label={text.cancel} />
                </div>
            </div>
        </form>
    );
};

type RowProps = { entry: AddonSetupEntry; busy: boolean; onEdit: () => void; onRemove: () => void };

const SetupRow = ({ entry, busy, onEdit, onRemove }: RowProps) => {
    const text = useTranslation(setupVaultText);
    const [feedback, setFeedback] = useState('');
    const details = entry.details;
    const copyProfile = async () => {
        if (!details.profileName) return;
        try { await navigator.clipboard.writeText(details.profileName); setFeedback(text.copied); }
        catch { setFeedback(text.copyFailed); }
    };
    return (
        <details>
            <summary className='setup-vault__summary'>{details.name} · {[details.addon, details.classTag, details.roleTag].filter(Boolean).join(' · ')}</summary>
            <div className='setup-vault__details'>
                {details.profileName && <p className='setup-vault__text'>{text.profileName}: {details.profileName}</p>}
                {details.notes && <p className='setup-vault__notes'>{details.notes}</p>}
                {details.importString && <SetupStringField value={details.importString} />}
                <div className='setup-vault__row'>
                    {details.profileName && <Button size='small' variant='ghost' onClick={copyProfile} label={text.copyProfile} />}
                    <Button size='small' variant='ghost' disabled={busy} onClick={onEdit} label={text.edit} />
                    <Button size='small' variant='ghost' disabled={busy} onClick={() => { if (window.confirm(text.confirm)) onRemove(); }} label={text.remove} />
                </div>
                <p className='setup-vault__status' role='status'>{feedback}</p>
            </div>
        </details>
    );
};

export const SetupVaultPanel = ({ workspaceId }: { workspaceId?: string }) => {
    const text = useTranslation(setupVaultText);
    const [entries, setEntries] = useState<AddonSetupEntry[]>();
    const [search, setSearch] = useState('');
    const [edit, setEdit] = useState<AddonSetupEntry>();
    const [failed, setFailed] = useState(false);
    const [busy, setBusy] = useState(false);
    const [reload, setReload] = useState(0);
    useEffect(() => {
        if (!workspaceId) return;
        const controller = new AbortController();
        void setupVaultRequest(workspaceId, controller.signal, 'GET').then(result => result.json() as Promise<AddonSetupEntry[]>)
            .then(items => { if (!controller.signal.aborted) setEntries(items); })
            .catch(() => { if (!controller.signal.aborted) setFailed(true); });
        return () => controller.abort();
    }, [workspaceId, reload]);
    if (!workspaceId) return <p className='setup-vault__text'>{text.selectWorkspace}</p>;
    const refresh = () => { setFailed(false); setEntries(undefined); setReload(value => value + 1); };
    const mutate = async (entry: AddonSetupEntry, remove: boolean) => {
        setBusy(true);
        setFailed(false);
        try {
            await setupVaultRequest(workspaceId, AbortSignal.timeout(15_000), remove ? 'DELETE' : 'PUT',
                remove ? `/${entry.id}?revision=${entry.revision}` : `/${entry.id}`,
                remove ? undefined : { expectedRevision: entry.revision, details: entry.details });
            setEdit(undefined);
            refresh();
        } catch { setFailed(true); }
        finally { setBusy(false); }
    };
    const term = search.trim().toLocaleLowerCase();
    const matches = entries?.filter(({ details }) => [details.name, details.profileName, details.addon, details.classTag, details.roleTag, details.notes]
        .some(value => value?.toLocaleLowerCase().includes(term))) ?? [];
    matches.sort((left, right) => left.details.name.localeCompare(right.details.name));
    return (
        <div className='setup-vault'>
            <p className='setup-vault__text'>{text.description}</p>
            {failed && <div className='setup-vault__failure'>
                <Message severity='error' text={text.failed} />
                <Button variant='ghost' onClick={refresh} label={text.reload} />
            </div>}
            {edit ? <SetupEditor key={edit.id} entry={edit} busy={busy} onCancel={() => setEdit(undefined)} onSave={entry => void mutate(entry, false)} />
                : entries ? <>
                    <div className='setup-vault__row'>
                        <LabeledTextInput label={text.search} value={search} onChange={setSearch} />
                        <Button variant='ghost' onClick={() => setEdit(newEntry())} disabled={busy || entries.length >= 200} label={text.add} />
                        <Button variant='ghost' onClick={refresh} disabled={busy} label={text.reload} />
                    </div>
                    {matches.length === 0 && <p className='setup-vault__text'>{text.empty}</p>}
                    {matches.map(entry => <SetupRow key={entry.id} entry={entry} busy={busy} onEdit={() => setEdit(entry)} onRemove={() => void mutate(entry, true)} />)}
                </> : !failed && <p role='status' className='setup-vault__status'>{text.loading}</p>}
        </div>
    );
};
