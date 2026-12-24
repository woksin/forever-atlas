// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import { Link as RouterLink, useLocation } from 'react-router-dom';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Surface, Tooltip } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { QueryState } from '../../../Design/QueryState';
import { designText } from '../../../Design/designText';
import { formatRelative } from '../../../Design/format';
import { formatInstant } from '../../../Farming/money';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { useNow } from '../../useNow';
import { CharacterRealmClock, RealmClocksInWorkspace } from './Reading';
import { realmClockText } from './realmClockText';
import '../../agenda.css';
import { currentRealmMinute, localOffsetChanges, nextRealmTime, observedRealmOffset, offsetFromLocal, parseRealmTime } from './realmTime';

const clockAnchor = 'realm-clock';

const useRealmClocks = (workspaceId: string) => {
    const [result] = RealmClocksInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    return { result, readings: result.data.filter(row => row.workspaceId.toString() === workspaceId) };
};

const clockTime = (minute: number, locale: string): string => new Intl.DateTimeFormat(locale, {
    hour: 'numeric', minute: '2-digit', timeZone: 'UTC',
}).format(minute * 60_000);

const signedTime = (offset: number): string => {
    const hours = Math.floor(Math.abs(offset) / 60).toString().padStart(2, '0');
    const minutes = (Math.abs(offset) % 60).toString().padStart(2, '0');
    return `${offset < 0 ? '−' : '+'}${hours}:${minutes}`;
};

const useClockDisplay = (reading: CharacterRealmClock['reading'] | undefined, now: Date) => {
    const locale = useLocale()?.formatLocale ?? 'en';
    const text = useTranslation(realmClockText);
    const at = reading ? new Date(reading.observedAt) : undefined;
    const offset = reading && at ? observedRealmOffset(reading.minuteOfDay, at, now) : undefined;
    if (!reading || offset === undefined) return { locale, text, offset, summary: text.unobserved, header: text.headerUnknown };

    const time = clockTime(currentRealmMinute(now, offset), locale);
    const summary = fillTemplate(text.observed, {
        realm: reading.realm, time, offset: signedTime(offsetFromLocal(now, offset)), age: formatRelative(at, now, locale),
    });
    return { locale, text, offset, summary, header: fillTemplate(text.headerTime, { realm: reading.realm, time }) };
};

const WorkspaceRealmClockLink = ({ workspaceId }: { workspaceId: string }) => {
    const { readings, result } = useRealmClocks(workspaceId);
    const now = useNow();
    const { header, summary } = useClockDisplay(readings[0]?.reading, now);
    const { query } = useTranslation(designText);
    const ready = result.isAuthorized && result.isSuccess && result.hasData;
    const detail = !result.isAuthorized ? query.unauthorized
        : result.isPerforming && !result.hasData ? query.loading
        : !result.isSuccess ? query.failure : summary;

    return (
        <Tooltip content={detail}>
            <RouterLink to={`/agenda/lockouts?workspace=${workspaceId}#${clockAnchor}`} className='agenda-link agenda-caption agenda-clock-link'>
                {ready ? header : detail}
            </RouterLink>
        </Tooltip>
    );
};

export const RealmClockHeader = () => {
    const { selected } = useSelectedWorkspace();
    const id = selected?.id.toString();
    return id ? <WorkspaceRealmClockLink key={id} workspaceId={id} /> : null;
};

const realmKey = (row: CharacterRealmClock): string => JSON.stringify([row.region.toString(), row.reading.realm]);

const RealmTimeConverter = ({ readings, now }: { readings: CharacterRealmClock[]; now: Date }) => {
    const [selectedRealm, setSelectedRealm] = useState('');
    const [input, setInput] = useState('');
    const reading = readings.find(row => realmKey(row) === selectedRealm) ?? readings[0];
    const { locale, text, offset, summary } = useClockDisplay(reading?.reading, now);
    const requested = parseRealmTime(input);
    const invalid = input.trim().length > 0 && requested === undefined;
    const converted = offset === undefined || requested === undefined ? undefined : nextRealmTime(requested, now, offset);

    return (
        <>
            {readings.length > 1 && reading && (
                <LabeledDropdown label={text.realm} value={realmKey(reading)} onChange={setSelectedRealm}
                    options={readings.map(row => ({ value: realmKey(row), label: fillTemplate(text.realmAndRegion, { realm: row.reading.realm, region: row.region.toString() }) }))} />
            )}
            {offset === undefined ? <div role='alert'><Message severity='warn' text={summary} live={false} /></div> : <p className='agenda-text'>{summary}</p>}
            <h3 className='agenda-heading agenda-heading--sub'>{text.converter}</h3>
            <LabeledTextInput label={text.input} value={input} onChange={setInput} autoComplete='off' maxLength={48}
                error={invalid ? text.invalid : undefined} help={invalid ? undefined : text.example} />
            {converted && <p role='status' className='agenda-text'>
                {fillTemplate(text.converted, { when: formatInstant(converted, '', locale), zone: Intl.DateTimeFormat().resolvedOptions().timeZone })}
            </p>}
            {converted && localOffsetChanges(now, converted) && <div role='alert'><Message severity='warn' text={text.daylightSaving} live={false} /></div>}
        </>
    );
};

export const RealmClockSection = ({ workspaceId, now }: { workspaceId: string; now: Date }) => {
    const { result, readings } = useRealmClocks(workspaceId);
    const text = useTranslation(realmClockText);
    const { hash, key } = useLocation();
    useEffect(() => {
        if (hash === `#${clockAnchor}`) document.getElementById(clockAnchor)?.scrollIntoView();
    }, [hash, key]);

    return (
        <Surface as='section' id={clockAnchor} aria-labelledby='realm-clock-title' className='agenda-panel agenda-panel--anchor'>
            <h2 id='realm-clock-title' className='agenda-heading'>{text.title}</h2>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
                <RealmTimeConverter key={workspaceId} readings={readings} now={now} />
            </QueryState>
        </Surface>
    );
};
