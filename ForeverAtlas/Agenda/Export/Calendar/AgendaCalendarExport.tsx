// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import { useLocation } from 'react-router-dom';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Button, Checkbox, Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { downloadCalendarLines } from '../../../Design/icsCalendar';
import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { agendaText } from '../../agendaText';
import { agendaCalendarLines, type CalendarKind } from './agendaCalendar';
import { agendaCalendarText } from './agendaCalendarText';
import { calendarEntries, type CalendarSnapshot } from './calendarEntries';

export const agendaCalendarAnchor = 'agenda-calendar-export';

interface ReadState {
    isReady: boolean;
    isAuthorized: boolean;
    isSuccess: boolean;
    isPerforming: boolean;
}

interface Props {
    snapshot: CalendarSnapshot;
    sources: Readonly<Record<CalendarKind, readonly ReadState[]>>;
}

export const AgendaCalendarExport = ({ snapshot, sources }: Props) => {
    const text = useTranslation(agendaCalendarText);
    const agenda = useTranslation(agendaText);
    const locale = useLocale()?.formatLocale;
    const kinds = Object.keys(text.kinds) as CalendarKind[];
    const [selected, setSelected] = useState<ReadonlySet<CalendarKind>>(() => new Set(kinds));
    const [failed, setFailed] = useState(false);
    const { hash, key } = useLocation();
    useEffect(() => {
        if (hash === `#${agendaCalendarAnchor}`) document.getElementById(agendaCalendarAnchor)?.focus();
    }, [hash, key]);
    const queries = [...selected].flatMap(kind => sources[kind]);
    const unavailable = queries.some(query => !query.isPerforming && (!query.isAuthorized || (query.isReady && !query.isSuccess)));
    const loading = queries.some(query => !query.isReady || query.isPerforming);
    const entries = unavailable || loading ? [] : calendarEntries(snapshot, text, agenda).filter(entry => selected.has(entry.kind));

    const download = () => {
        if (!entries.length) return;
        try {
            const lines = agendaCalendarLines(entries, { selected, workspaceId: snapshot.workspaceId, stamp: new Date(), text, staleLabel: agenda.states.stale, locale });
            downloadCalendarLines(lines, 'forever-atlas-agenda.ics');
            setFailed(false);
        } catch {
            setFailed(true);
        }
    };

    return (
        <Surface as='section' id={agendaCalendarAnchor} aria-labelledby='agenda-calendar-title' tabIndex={-1} className='agenda-panel agenda-panel--anchor agenda-stack'>
            <h2 id='agenda-calendar-title' className='agenda-heading'>{text.title}</h2>
            <p className='agenda-text'>{text.intro}</p>
            <ExportNotice audience={ExportAudience.Private} />
            <div className='agenda-inline'>
                {kinds.map(kind => <Checkbox key={kind} label={text.kinds[kind]} checked={selected.has(kind)} onChange={checked => {
                    setSelected(previous => {
                        const next = new Set(previous);
                        if (checked) next.add(kind);
                        else next.delete(kind);
                        return next;
                    });
                    setFailed(false);
                }} />)}
            </div>
            {unavailable ? <div role='alert'><Message severity='warn' text={text.unavailable} live={false} /></div>
                : loading || !entries.length ? <p className='agenda-text agenda-secondary' role='status'>{loading ? text.loading : text.empty}</p> : null}
            <div><Button variant='outline' disabled={!entries.length} onClick={download}>{text.download}</Button></div>
            {failed && <div role='alert'><Message severity='error' text={text.failed} live={false} /></div>}
        </Surface>
    );
};
