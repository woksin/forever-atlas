// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useId, useState } from 'react';
import { Alert, Box, Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { AddonSetupDetails, AddonSetupEntry, addons, setupVaultRequest } from './setupVaultApi';
import { setupVaultText } from './setupVaultText';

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
        <Stack spacing={1}>
            <TextField id={fieldId} label={text.importString} value={value ?? ''} multiline minRows={2} maxRows={5}
                helperText={onPasteString ? text.pasteHint : undefined} slotProps={{ input: { readOnly: true, sx: { fontFamily: 'monospace' } },
                    htmlInput: { spellCheck: false, autoComplete: 'off' } }}
                onPaste={onPasteString ? event => { event.preventDefault(); paste(event.clipboardData.getData('text/plain')); } : undefined} />
            <Stack direction='row' flexWrap='wrap' gap={1}>
                <Button size='small' onClick={copy} disabled={!value}>{text.copyString}</Button>
                {onPasteString && <>
                    <Button size='small' onClick={fromClipboard}>{text.paste}</Button>
                    <Button size='small' disabled={!value} onClick={() => { onPasteString(undefined); setFeedback(''); }}>{text.clear}</Button>
                </>}
            </Stack>
            <Typography variant='body2' role='status'>{feedback}</Typography>
        </Stack>
    );
};

type EditorProps = { entry: AddonSetupEntry; busy: boolean; onCancel: () => void; onSave: (entry: AddonSetupEntry) => void };

const SetupEditor = ({ entry, busy, onCancel, onSave }: EditorProps) => {
    const text = useTranslation(setupVaultText);
    const [details, setDetails] = useState(entry.details);
    const set = (field: keyof AddonSetupDetails, value?: string) => setDetails(current => ({ ...current, [field]: value }));
    return (
        <Box component='form' onSubmit={event => { event.preventDefault(); onSave({ ...entry, details }); }}>
            <Stack spacing={1.5}>
                <TextField label={text.name} value={details.name} onChange={event => set('name', event.target.value)}
                    required slotProps={{ htmlInput: { maxLength: 100 } }} />
                <TextField label={text.addon} value={details.addon} onChange={event => set('addon', event.target.value)} select>
                    {addons.map(addon => <MenuItem key={addon} value={addon}>{addon}</MenuItem>)}
                </TextField>
                {(['classTag', 'roleTag', 'profileName', 'notes'] as const).map(field => (
                    <TextField key={field} label={text[field]} value={details[field] ?? ''} multiline={field === 'notes'}
                        slotProps={{ htmlInput: { maxLength: field === 'notes' ? 500 : field === 'profileName' ? 100 : 32 } }}
                        onChange={event => set(field, event.target.value)} />
                ))}
                <SetupStringField value={details.importString} onPasteString={value => set('importString', value)} />
                <Stack direction='row' gap={1}>
                    <Button type='submit' variant='contained' disabled={busy || !details.name.trim() || !(details.profileName?.trim() || details.importString)}>{text.save}</Button>
                    <Button disabled={busy} onClick={onCancel}>{text.cancel}</Button>
                </Stack>
            </Stack>
        </Box>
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
        <Box component='details'>
            <Box component='summary' sx={{ cursor: 'pointer', overflowWrap: 'anywhere' }}>{details.name} · {[details.addon, details.classTag, details.roleTag].filter(Boolean).join(' · ')}</Box>
            <Stack spacing={1} sx={{ py: 1, overflowWrap: 'anywhere' }}>
                {details.profileName && <Typography variant='body2'>{text.profileName}: {details.profileName}</Typography>}
                {details.notes && <Typography variant='body2' sx={{ whiteSpace: 'pre-wrap' }}>{details.notes}</Typography>}
                {details.importString && <SetupStringField value={details.importString} />}
                <Stack direction='row' flexWrap='wrap' gap={1}>
                    {details.profileName && <Button size='small' onClick={copyProfile}>{text.copyProfile}</Button>}
                    <Button size='small' disabled={busy} onClick={onEdit}>{text.edit}</Button>
                    <Button size='small' disabled={busy} onClick={() => { if (window.confirm(text.confirm)) onRemove(); }}>{text.remove}</Button>
                </Stack>
                <Typography variant='body2' role='status'>{feedback}</Typography>
            </Stack>
        </Box>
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
    if (!workspaceId) return <Typography variant='body2'>{text.selectWorkspace}</Typography>;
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
        <Stack spacing={1.5}>
            <Typography variant='body2'>{text.description}</Typography>
            {failed && <Alert severity='error' action={<Button onClick={refresh}>{text.reload}</Button>}>{text.failed}</Alert>}
            {edit ? <SetupEditor key={edit.id} entry={edit} busy={busy} onCancel={() => setEdit(undefined)} onSave={entry => void mutate(entry, false)} />
                : entries ? <>
                    <Stack direction='row' flexWrap='wrap' gap={1}>
                        <TextField size='small' label={text.search} value={search} onChange={event => setSearch(event.target.value)} />
                        <Button onClick={() => setEdit(newEntry())} disabled={busy || entries.length >= 200}>{text.add}</Button>
                        <Button onClick={refresh} disabled={busy}>{text.reload}</Button>
                    </Stack>
                    {matches.length === 0 && <Typography variant='body2'>{text.empty}</Typography>}
                    {matches.map(entry => <SetupRow key={entry.id} entry={entry} busy={busy} onEdit={() => setEdit(entry)} onRemove={() => void mutate(entry, true)} />)}
                </> : !failed && <Typography role='status'>{text.loading}</Typography>}
        </Stack>
    );
};
