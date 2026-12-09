// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, Surface, TextArea } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import '../../../Design/LabeledField.css';
import { QueryState } from '../../../Design/QueryState';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { pvpText } from '../../../Progression/Pvp/pvpText';
import { PvpBonusWeekNoteInWorkspace, SetPvpBonusWeekNote } from './NoteSetting';
import { PvpBonusWeekNotePanelViewModel } from './PvpBonusWeekNotePanelViewModel';
import '../../agenda.css';

export const PvpBonusWeekNotePanel = withViewModel<PvpBonusWeekNotePanelViewModel, { workspaceId: Guid }>(PvpBonusWeekNotePanelViewModel, ({ viewModel: runner, props: { workspaceId } }) => {
    const [result] = PvpBonusWeekNoteInWorkspace.use({ workspaceId });
    const [command] = SetPvpBonusWeekNote.use();
    const { note: text } = useTranslation(pvpText);
    const noteId = useId();
    const dateId = useId();
    const [draft, setDraft] = useState<{ date: string; note: string }>();
    const saved = result.data[0];
    const save = async (date?: string, note?: string) => {
        const done = await runner.save(command, workspaceId, date, note, text.failed);
        if (done) setDraft(undefined);
    };
    const canSave = !!draft && /^\d{4}-\d{2}-\d{2}$/.test(draft.date) && !!draft.note.trim();

    return <Surface as='section' aria-labelledby='pvp-bonus-note' className='agenda-panel'>
        <h2 id='pvp-bonus-note' className='agenda-heading'>{text.heading}</h2>
        <p className='agenda-text agenda-text--small agenda-secondary'>{text.explanation}</p>
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
            {saved && <div>
                <span className='agenda-caption agenda-secondary'>{fillTemplate(text.entered, { date: saved.resetDate })}</span>
                <p className='agenda-text agenda-text--small agenda-prewrap'>{saved.text}</p>
            </div>}
            {draft ? <form onSubmit={event => { event.preventDefault(); if (canSave) void save(draft.date, draft.note); }}
                className='agenda-fields'>
                <div className='labeled-field'>
                    <label htmlFor={dateId}>{text.date}<span className='labeled-field__required' aria-hidden='true'> *</span></label>
                    <input id={dateId} required type='date' value={draft.date} onChange={event => setDraft({ ...draft, date: event.target.value })} />
                </div>
                <div className='labeled-field agenda-grow'>
                    <label htmlFor={noteId}>{text.text}<span className='labeled-field__required' aria-hidden='true'> *</span></label>
                    <TextArea id={noteId} required rows={2} maxLength={300} value={draft.note} onChange={note => setDraft({ ...draft, note })} />
                </div>
                <Button type='submit' variant='solid' disabled={runner.busy || !canSave}>{text.save}</Button>
                <Button variant='ghost' disabled={runner.busy} onClick={() => { runner.clear(); setDraft(undefined); }}>{text.cancel}</Button>
            </form> : <div className='agenda-inline'>
                <Button variant='ghost' disabled={runner.busy} onClick={() => { runner.clear(); setDraft({ date: saved?.resetDate ?? '', note: saved?.text ?? '' }); }}>
                    {saved ? text.edit : text.add}
                </Button>
                {saved && <Button variant='ghost' disabled={runner.busy} onClick={() => void save()}>{text.remove}</Button>}
            </div>}
            {runner.error && <div role='alert'><Message severity='error' text={runner.error} live={false} /></div>}
        </QueryState>
    </Surface>;
});
