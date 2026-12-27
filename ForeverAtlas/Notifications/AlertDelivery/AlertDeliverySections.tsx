// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { useAccessibility } from '../../Design/AccessibilityContext';
import { QueryState } from '../../Design/QueryState';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useVisitDigest, type VisitDigest } from '../../Today/SinceLastVisit/visitContext';
import { BrowserNotificationContext } from '../BrowserNotificationContext';
import { notificationsText } from '../notificationsText';
import { AlertDeliveryInWorkspace, type AlertDeliveryLog } from './Listing/Listing';
import { MissedRemindersForVisit } from './Missed/Missed';
import '../../Agenda/agenda.css';

const groupByDay = (rows: AlertDeliveryLog[], day: Intl.DateTimeFormat) => {
    const groups = new Map<string, AlertDeliveryLog[]>();
    for (const row of rows) {
        const key = day.format(row.at);
        const entries = groups.get(key);
        if (entries) entries.push(row);
        else groups.set(key, [row]);
    }
    return groups;
};

const useDeliveryDates = () => {
    const { locale } = useMessageFormat();
    const { preferences } = useAccessibility();
    const hour12 = preferences.timeFormat === 'system' ? undefined : preferences.timeFormat === 'hour12';
    return {
        day: new Intl.DateTimeFormat(locale, { dateStyle: 'long' }),
        time: new Intl.DateTimeFormat(locale, { timeStyle: 'short', hour12 }),
        dateTime: new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'short', hour12 }),
    };
};

const DeliveryLog = ({ workspaceId }: { workspaceId: Guid }) => {
    const { deliveryLog: text, categories } = useTranslation(notificationsText);
    const notifications = useContext(BrowserNotificationContext);
    const { day, time } = useDeliveryDates();
    const [result] = AlertDeliveryInWorkspace.use({ workspaceId, timeZoneId: day.resolvedOptions().timeZone });
    const status = (reason?: string) => reason === 'quiet-hours' ? text.quiet : reason === 'permission-blocked' ? text.blocked : reason ? text.unknown : text.shown;
    return (
        <Surface as='section' className='agenda-panel agenda-wrap' aria-labelledby='alert-delivery-log'>
            <h2 id='alert-delivery-log' className='agenda-heading'>{text.title}</h2>
            <p className='alert-history-secondary'>{text.intro}</p>
            {notifications?.heldRecordingFailed && <Message severity='warn' text={text.writeFailed} />}
            <QueryState {...result} hasData={result.hasData} isEmpty={!result.data.length} emptyMessage={text.empty}>
                {[...groupByDay(result.data, day)].map(([label, rows]) => (
                    <div key={label} className='agenda-stack agenda-stack--tight'>
                        <h3 className='agenda-heading agenda-heading--sub'>{label}</h3>
                        <ul className='agenda-stack agenda-stack--tight'>
                            {rows.map(row => (
                                <li key={row.id.toString()}>
                                    <time dateTime={row.at.toISOString()}>{time.format(row.at)}</time> · {categories[row.kind] ?? row.kind} · {row.title} · {row.detail} · {status(row.reason)}
                                </li>
                            ))}
                        </ul>
                    </div>
                ))}
            </QueryState>
        </Surface>
    );
};

const MissedList = ({ workspaceId, visit }: { workspaceId: Guid; visit: VisitDigest }) => {
    const { deliveryLog: text } = useTranslation(notificationsText);
    const { dateTime } = useDeliveryDates();
    const [result] = MissedRemindersForVisit.use({ workspaceId, previousVisit: visit.previous.toISOString(), currentVisit: visit.current.toISOString() });
    return (
        <QueryState {...result} hasData={result.hasData} isEmpty={!result.data.length} emptyMessage={text.noneMissed}>
            <ul className='agenda-stack agenda-stack--tight'>
                {result.data.map(row => (
                    <li key={row.id.toString()}>
                        <time dateTime={row.dueAt.toISOString()}>{dateTime.format(row.dueAt)}</time> · {row.text}
                    </li>
                ))}
            </ul>
        </QueryState>
    );
};

export const AlertDeliverySections = ({ workspaceId }: { workspaceId: Guid }) => {
    const { deliveryLog: text } = useTranslation(notificationsText);
    const visit = useVisitDigest();
    return (
        <>
            <DeliveryLog workspaceId={workspaceId} />
            <Surface as='section' className='agenda-panel agenda-wrap' aria-labelledby='alert-delivery-missed'>
                <h2 id='alert-delivery-missed' className='agenda-heading'>{text.missed}</h2>
                {visit?.workspaceId === workspaceId.toString()
                    ? <MissedList workspaceId={workspaceId} visit={visit} />
                    : <p className='alert-history-secondary'>{text.noPreviousVisit}</p>}
            </Surface>
        </>
    );
};
