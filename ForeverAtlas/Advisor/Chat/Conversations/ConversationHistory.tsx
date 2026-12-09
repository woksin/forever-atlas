// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useEffect, useId, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { Button, Surface, TextInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Dropdown } from '@cratis/components/Dropdown';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { advisorFailure } from '../../advisorApi';
import { advisorText } from '../../advisorText';
import { ConversationDetail } from './ConversationDetail';
import { Conversation, ConversationSummary, conversationApi } from './conversationApi';
import '../../advisor.css';

export const ConversationHistory = ({ workspace, revision }: { workspace: string; revision: number }) => {
    const { conversations: text, failures } = useTranslation(advisorText);
    const { dateTime } = useMessageFormat();
    const [confirm] = useConfirmationDialog();
    const id = useId();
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
    }, [workspace, revision, refresh]);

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
    const options = [
        { value: '', label: text.select },
        ...(items ?? []).map(item => ({
            value: item.id,
            label: `${item.title ?? `${text.unreadable} (${item.id.slice(0, 8)})`}${item.updatedAt ? ` · ${dateTime(item.updatedAt)}` : ''}`,
        })),
    ];
    return <Surface as='section' className='advisor-card'>
        <p className='advisor-text advisor-text--secondary'>{text.intro}</p>
        <Button className='advisor-start' variant='ghost' disabled={busy} onClick={() => setRefresh(value => value + 1)}>{text.refresh}</Button>
        {error && <Message severity='error' text={error} />}
        {loading && <p role='status' className='advisor-text'>{text.loading}</p>}
        {items?.length === 0 && !loading && <p className='advisor-text'>{text.empty}</p>}
        {!!items?.length && <div className='advisor-field'>
            <label id={`${id}-select-label`} htmlFor={`${id}-select`}>{text.select}</label>
            <Dropdown<string | null> id={`${id}-select`} aria-labelledby={`${id}-select-label`} placeholder='' options={options}
                optionValue='value' optionLabel='label' value={selected?.id ?? ''} onChange={next => select(next ?? '')} disabled={busy} />
        </div>}
        {selected && <div className='advisor-row'>
            <Button variant='ghost' disabled={busy || !selected.title || !!open || title !== undefined} onClick={reopen}>{text.open}</Button>
            <Button variant='ghost' disabled={busy || !selected.title || title !== undefined} onClick={() => setTitle(selected.title ?? '')}>{text.rename}</Button>
            <Button variant='ghost' tone='critical' disabled={busy || title !== undefined} onClick={remove}>{text.delete}</Button>
        </div>}
        {selected && title !== undefined && <form className='advisor-stack' onSubmit={rename}>
            <div className='advisor-field'>
                <label htmlFor={`${id}-name`}>{text.name}</label>
                <TextInput id={`${id}-name`} value={title} onChange={setTitle} required disabled={busy} maxLength={100} />
            </div>
            <div className='advisor-row'>
                <Button type='submit' variant='ghost' disabled={busy || !title.trim()}>{text.rename}</Button>
                <Button variant='ghost' disabled={busy} onClick={() => setTitle(undefined)}>{text.cancel}</Button>
            </div>
        </form>}
        {selected && open?.id === selected.id && <ConversationDetail key={open.id} conversation={open} />}
    </Surface>;
};
