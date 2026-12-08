// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useEffect, useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, TextArea } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { Panel } from '../../../Design/Planning';
import { readStatus } from '../../recapBlocks';
import { weeklyReviewText } from '../weeklyReviewText';
import { ReflectionPanelViewModel } from './ReflectionPanelViewModel';
import { ReflectionForWeek, SaveWeeklyReflection } from './Reflection';
import './ReflectionPanel.css';

type Fields = { worked: string; didNotWork: string; nextFocus: string };
const blank: Fields = { worked: '', didNotWork: '', nextFocus: '' };
const fields = ['worked', 'didNotWork', 'nextFocus'] as const;

export const ReflectionPanel = withViewModel<ReflectionPanelViewModel, { workspaceId: Guid; weekStart: string }>(ReflectionPanelViewModel, ({ viewModel: runner, props: { workspaceId, weekStart } }) => {
    const text = useTranslation(weeklyReviewText);
    const idPrefix = useId();
    const [query] = ReflectionForWeek.use({ workspaceId, weekStart });
    const [save] = SaveWeeklyReflection.use();
    const [draft, setDraft] = useState<Fields>();
    const [pending, setPending] = useState<Fields>();
    const [saved, setSaved] = useState(false);
    const read = query.data?.[0] ?? blank;
    const { worked, didNotWork, nextFocus } = read;
    const values = draft ?? pending ?? read;
    const status = readStatus(query);
    useEffect(() => {
        if (pending?.worked === worked && pending.didNotWork === didNotWork && pending.nextFocus === nextFocus) setPending(undefined);
    }, [pending, worked, didNotWork, nextFocus]);

    const submit = async (event: FormEvent) => {
        event.preventDefault();
        if (!draft || runner.busy || status) return;
        const update = { worked: draft.worked.trim(), didNotWork: draft.didNotWork.trim(), nextFocus: draft.nextFocus.trim() };
        save.workspaceId = workspaceId as never;
        save.weekStart = weekStart;
        save.worked = update.worked;
        save.didNotWork = update.didNotWork;
        save.nextFocus = update.nextFocus;
        if (await runner.run(save, text.saveFailed)) {
            setPending(update);
            setDraft(undefined);
            setSaved(true);
        }
    };

    return <Panel title={text.reflection}>
        <p className='reflection-text reflection-muted'>{text.privacy}</p>
        {status ? <p role='status' className='reflection-text'>{text[status]}</p> :
            <form className='reflection-form' onSubmit={submit}>
                {fields.map(field => <div key={field} className='reflection-field'>
                    <label htmlFor={`${idPrefix}-${field}`}>{text[field]}</label>
                    <TextArea id={`${idPrefix}-${field}`} value={values[field]} rows={2} disabled={runner.busy} maxLength={300}
                        onChange={value => { setDraft({ ...values, [field]: value }); setSaved(false); runner.clear(); }} />
                </div>)}
                <div><Button type='submit' disabled={!draft || runner.busy}>{runner.busy ? text.saving : text.save}</Button></div>
                {runner.error && <Message severity='error' text={runner.error} />}
                {saved && <p role='status' className='reflection-text'>{text.saved}</p>}
            </form>}
    </Panel>;
});
