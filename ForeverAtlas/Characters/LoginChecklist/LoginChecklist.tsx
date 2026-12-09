// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { Link } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Surface } from '@cratis/components/Common';
import { Tag } from '@cratis/components/Display';
import { useCharacterAgendaItems } from '../../Agenda/useAgendaItems';
import { useNow } from '../../Agenda/useNow';
import { formatRelative } from '../../Design/format';
import { DemoChip } from '../../Design/Planning';
import { StorageCapacityForCharacter } from '../../Inventory/Storage/Capacity/Capacity';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import type { Advice } from '../../Today/Advice/Current/adviceTypes';
import { useActivityText } from '../../Today/Advice/Current/useActivityText';
import { labelOf, todayText } from '../../Today/todayText';
import { agendaChecklistRows, bagChecklistRows, todayChecklistRows } from './loginChecklistRows';
import type { ChecklistRow } from './loginChecklistRows';
import { loginChecklistText } from './loginChecklistText';
import './LoginChecklist.css';

interface EvidenceProps {
    characterId: string;
    workspaceId: Guid;
    advice?: Advice;
    adviceLoading?: boolean;
    adviceUnavailable?: boolean;
}

const ChecklistLine = ({ row, now }: { row: ChecklistRow; now: Date }) => {
    const text = useTranslation(loginChecklistText);
    const format = useMessageFormat();
    const age = row.evidenceAt
        ? format.fill(row.page === 'today' ? text.oldestEvidenceAge : text.evidenceAge, { age: formatRelative(row.evidenceAt, now, format.locale) })
        : text.unknownAge;
    return (
        <li className='login-checklist__line'>
            <span>{row.title}</span>
            <span className='login-checklist__caption'>{age}</span>
            {row.someUndated && <span className='login-checklist__caption'>{text.undatedEvidence}</span>}
            {row.stale && <Tag severity='warn' value={text.stale} />}
            {row.usesFixture && <Tag severity='secondary' value={text.fixture} />}
            <Link to={row.to}>{text[row.page]}</Link>
        </li>
    );
};

const useChecklistRows = ({ characterId, workspaceId, advice, adviceLoading, adviceUnavailable }: EvidenceProps) => {
    const text = useTranslation(loginChecklistText);
    const format = useMessageFormat();
    const activityText = useActivityText();
    const { eligibility } = useTranslation(todayText);
    const now = useNow();
    const agenda = useCharacterAgendaItems(workspaceId, now);
    const [capacity] = StorageCapacityForCharacter.use({ workspaceId, characterId: Guid.parse(characterId) });
    const queries = [agenda.timers, agenda.reminders, agenda.mail, agenda.equipment, capacity];
    const loading = adviceLoading || queries.some(query => query.isPerforming && !query.hasData);
    const unavailable = adviceUnavailable || queries.some(query => !query.isAuthorized || (!query.isPerforming && !query.isSuccess));
    const presentation = { now, text, format };
    const rows = [
        ...agendaChecklistRows(agenda.items, characterId, presentation),
        ...(!capacity.isPerforming || capacity.isReady && capacity.hasData ? bagChecklistRows(capacity.data[0]?.bags ?? undefined, presentation) : []),
        ...todayChecklistRows(advice?.activities ?? [], characterId, now, (activity, stale) => format.fill(text.pick, {
            label: activityText.checklistTitle(activity),
            state: labelOf(eligibility, stale ? 'verify-first' : activity.eligibility),
        })),
    ];
    return { rows, now, loading, unavailable, text };
};

const ChecklistEvidence = (props: EvidenceProps) => {
    const { rows, now, loading, unavailable, text } = useChecklistRows(props);
    return (
        <div className='login-checklist__evidence'>
            <p className='login-checklist__text login-checklist__text--secondary'>{text.note}</p>
            {props.advice?.isDemo && <div><DemoChip /></div>}
            {loading && <p role='status' className='login-checklist__text'>{text.loading}</p>}
            {unavailable && <p role='status' className='login-checklist__text'>{text.unavailable}</p>}
            {rows.length > 0
                ? <ul className='login-checklist__list'>
                    {rows.map(row => <ChecklistLine key={row.key} row={row} now={now} />)}
                </ul>
                : !loading && !unavailable && <p className='login-checklist__text login-checklist__text--secondary'>{text.empty}</p>}
        </div>
    );
};

/** One checklist, expanded on the hub and on demand on the filtered Today page. */
export const LoginChecklist = ({ compact, characterName, ...evidence }: EvidenceProps & { compact?: boolean; characterName: string }) => {
    const text = useTranslation(loginChecklistText);
    const format = useMessageFormat();
    const id = useId();
    const [open, setOpen] = useState(false);
    const title = compact ? format.fill(text.forCharacter, { character: characterName }) : text.title;
    if (compact) return (
        <details className='login-checklist__accordion' open={open} onToggle={event => setOpen(event.currentTarget.open)}>
            <summary id={id} className='login-checklist__summary'>
                <h3 className='login-checklist__compact-title'>{title}</h3>
            </summary>
            {open && <div id={`${id}-content`} className='login-checklist__accordion-content'><ChecklistEvidence {...evidence} /></div>}
        </details>
    );
    return (
        <Surface as='section' className='login-checklist' aria-labelledby={id}>
            <h2 id={id} className='login-checklist__title'>{title}</h2>
            <ChecklistEvidence {...evidence} />
        </Surface>
    );
};
