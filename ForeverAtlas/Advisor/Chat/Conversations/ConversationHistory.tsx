// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useEffect, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { Alert, Button, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { advisorFailure } from '../../advisorApi';
import { advisorText } from '../../advisorText';
import { ConversationDetail } from './ConversationDetail';
import { Conversation, ConversationSummary, conversationApi } from './conversationApi';

export const ConversationHistory = ({ workspace, revision }: { workspace: string; revision: number }) => {
    const { conversations: text, failures } = useTranslation(advisorText);
    const { dateTime } = useMessageFormat();
    const [confirm] = useConfirmationDialog();
    const [items, setItems] = useState<ConversationSummary[]>();
    const [selectedId, setSelectedId] = useState('');
    const [open, setOpen] = useState<Conversation>();
    const [title, setTitle] = useState<string>();
    const [loading, setLoading] = useState(true);
    const [working, setWorking] = useState(false);
    const [refresh, setRefresh] = useState(0);
    const [error, setError] = useState<string>();
    const operation = useRef<AbortController | null>(null);
    useEffect(() => () => operation.current?.abort(), []);

    useEffect(() => {
        const controller = new AbortController();
        const { signal } = controller;
        setLoading(true);
        setError(undefined);
        void conversationApi.list(workspace, signal).then(result => {
            if (!signal.aborted) setItems(result);
        }, failure => {
            if (!signal.aborted) setError(advisorFailure(failure, text.loadFailed, failures));
        }).finally(() => { if (!signal.aborted) setLoading(false); });
        return () => controller.abort();
    }, [workspace, revision, refresh]); // eslint-disable-line react-hooks/exhaustive-deps

    const perform = async (action: (signal: AbortSignal) => Promise<void>, failure: string) => {
        if (operation.current || loading) return;
        const controller = new AbortController();
        operation.current = controller;
        setWorking(true);
        setError(undefined);
        try { await action(controller.signal); }
        catch (error) {
            if (!controller.signal.aborted) setError(advisorFailure(error, failure, failures));
        } finally {
            operation.current = null;
            if (!controller.signal.aborted) setWorking(false);
        }
    };

    const select = (id: string) => {
        setSelectedId(id);
        setOpen(undefined);
        setTitle(undefined);
        setError(undefined);
    };
    const reopen = () => void perform(async signal => {
        const conversation = await conversationApi.open(workspace, selectedId, signal);
        if (!signal.aborted) setOpen(conversation);
    }, text.openFailed);
    const rename = (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        if (!title?.trim()) return;
        void perform(async signal => {
            const updated = await conversationApi.rename(workspace, selectedId, title, signal);
            if (signal.aborted) return;
            setItems(current => [updated, ...(current ?? []).filter(item => item.id !== updated.id)]);
            setOpen(current => current && updated.title !== null && updated.updatedAt !== null
                ? { ...current, title: updated.title, updatedAt: updated.updatedAt } : current);
            setTitle(undefined);
        }, text.renameFailed);
    };
    const remove = () => void perform(async signal => {
        const result = await confirm(text.confirmDelete, text.deleteWarning, DialogButtons.YesNo);
        if (result !== DialogResult.Yes || signal.aborted) return;
        await conversationApi.delete(workspace, selectedId, signal);
        if (signal.aborted) return;
        setItems(current => current?.filter(item => item.id !== selectedId));
        select('');
    }, text.deleteFailed);

    const selected = items?.find(item => item.id === selectedId);
    const busy = loading || working;
    return <Paper variant='outlined' sx={{ p: 2 }}>
        <Stack spacing={2}>
            <Typography color='text.secondary'>{text.intro}</Typography>
            <Button sx={{ alignSelf: 'start' }} disabled={busy} onClick={() => setRefresh(value => value + 1)}>{text.refresh}</Button>
            {error && <Alert severity='error'>{error}</Alert>}
            {loading && <Typography role='status'>{text.loading}</Typography>}
            {items?.length === 0 && !loading && <Typography>{text.empty}</Typography>}
            {!!items?.length && <TextField select label={text.select} value={selected?.id ?? ''} onChange={event => select(event.target.value)} disabled={busy}>
                <MenuItem value=''>{text.select}</MenuItem>
                {items.map(item => <MenuItem key={item.id} value={item.id} sx={{ whiteSpace: 'normal', overflowWrap: 'anywhere' }}>
                    {item.title ?? `${text.unreadable} (${item.id.slice(0, 8)})`}{item.updatedAt && ` · ${dateTime(item.updatedAt)}`}
                </MenuItem>)}
            </TextField>}
            {selected && <Stack direction='row' spacing={1} useFlexGap flexWrap='wrap'>
                <Button disabled={busy || !selected.title || !!open || title !== undefined} onClick={reopen}>{text.open}</Button>
                <Button disabled={busy || !selected.title || title !== undefined} onClick={() => setTitle(selected.title ?? '')}>{text.rename}</Button>
                <Button disabled={busy || title !== undefined} color='error' onClick={remove}>{text.delete}</Button>
            </Stack>}
            {selected && title !== undefined && <Stack component='form' spacing={1} onSubmit={rename}>
                <TextField label={text.name} value={title} onChange={event => setTitle(event.target.value)} required disabled={busy}
                    slotProps={{ htmlInput: { maxLength: 100 } }} />
                <Stack direction='row' spacing={1}>
                    <Button type='submit' disabled={busy || !title.trim()}>{text.rename}</Button>
                    <Button disabled={busy} onClick={() => setTitle(undefined)}>{text.cancel}</Button>
                </Stack>
            </Stack>}
            {selected && open?.id === selected.id && <ConversationDetail key={open.id} conversation={open} />}
        </Stack>
    </Paper>;
};
