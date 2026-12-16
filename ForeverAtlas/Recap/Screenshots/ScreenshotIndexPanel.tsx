// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useMemo, useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { PlayReceiptsInWorkspace } from '../../Agenda/PlaySessions/Listing/Listing';
import { JournalNotesInWorkspace } from '../../Characters/Journal/Listing/Listing';
import { NativeCardTable } from '../../Design/NativeCardTable';
import { QueryState } from '../../Design/QueryState';
import { useAccessibility } from '../../Design/AccessibilityContext';
import { fillTemplate } from '../../Localization/fillTemplate';
import { InstanceRecapsInWorkspace } from '../../Progression/Instances/Recaps/Recaps';
import { hasDirectLoopbackSession } from '../../Security/localSession';
import { formatInZone } from '../recapPeriod';
import { readStatus } from '../recapBlocks';
import { ScreenshotListingForWorkspace } from './Indexing/Indexing';
import type { ScreenshotListingReport } from './Indexing/ScreenshotListingReport';
import { nearestScreenshotRecord, screenshotSources } from './screenshotLinks';
import { screenshotText } from './screenshotText';

const windows = [5, 15, 30, 60, 120];
const windowKey = 'forever-atlas:screenshot-match-window';

const readWindow = () => {
    try {
        const saved = Number(localStorage.getItem(windowKey));
        return windows.includes(saved) ? saved : 30;
    } catch { return 30; }
};

const useWindow = () => {
    const [minutes, setMinutes] = useState(readWindow);
    return [minutes, (value: number) => {
        setMinutes(value);
        try { localStorage.setItem(windowKey, String(value)); } catch { /* The window still applies to this view. */ }
    }] as const;
};

interface Props { workspaceId: Guid; timeZone: string }

export const ScreenshotIndexPanel = ({ isDemo, ...props }: Props & { isDemo: boolean }) =>
    !isDemo && hasDirectLoopbackSession() ? <LocalScreenshotIndex {...props} /> : null;

const LocalScreenshotIndex = ({ workspaceId, timeZone }: Props) => {
    const text = useTranslation(screenshotText);
    const [query] = ScreenshotListingForWorkspace.use({ workspaceId });
    const report = query.data[0]?.report;
    return <Surface as='section' className='recap-section'>
        <h2 className='recap-heading'>{text.title}</h2>
        <p className='recap-text'>{text.caveat}</p>
        <QueryState isPerforming={query.isPerforming} isReady={query.isReady} hasData={query.hasData}
            isAuthorized={query.isAuthorized} isSuccess={query.isSuccess} isEmpty={!report} emptyMessage={text.notScanned}>
            {report && <ScreenshotListingView report={report} workspaceId={workspaceId} timeZone={timeZone} />}
        </QueryState>
    </Surface>;
};

const ScreenshotListingView = ({ report, ...props }: Props & { report: ScreenshotListingReport }) => {
    const text = useTranslation(screenshotText);
    const locale = useLocale()?.formatLocale;
    return <>
        {report.skipped > 0 && <p className='recap-text'>{fillTemplate(text.skipped, { count: report.skipped.toLocaleString(locale) })}</p>}
        {report.files.length ? <MatchedScreenshots {...props} report={report} /> : <p className='recap-text'>{text.empty}</p>}
    </>;
};

const useScreenshotSources = (workspaceId: Guid) => {
    const [receipts] = PlayReceiptsInWorkspace.use({ workspaceId });
    const [runs] = InstanceRecapsInWorkspace.use({ workspaceId });
    const [journal] = JournalNotesInWorkspace.use({ workspaceId });
    const statuses = [receipts, runs, journal].map(readStatus);
    const sessionData = statuses[0] ? undefined : receipts.data;
    const runData = statuses[1] ? undefined : runs.data;
    const journalData = statuses[2] ? undefined : journal.data;
    const records = useMemo(() => screenshotSources(sessionData ?? [], runData ?? [], journalData ?? []), [sessionData, runData, journalData]);
    return { records, loading: statuses.includes('loading'), incomplete: statuses.includes('unavailable') };
};

const MatchedScreenshots = ({ report, workspaceId, timeZone }: Props & { report: ScreenshotListingReport }) => {
    const text = useTranslation(screenshotText);
    const locale = useLocale()?.formatLocale;
    const { preferences } = useAccessibility();
    const [minutes, setMinutes] = useWindow();
    const fieldId = useId();
    const { records, loading, incomplete } = useScreenshotSources(workspaceId);
    const matches = useMemo(() => report.files.map(file => nearestScreenshotRecord(file.modifiedAt, records, minutes)), [report.files, records, minutes]);
    const formatAt = formatInZone(locale, timeZone, preferences.timeFormat);
    const formatMinutes = new Intl.NumberFormat(locale, { style: 'unit', unit: 'minute', maximumFractionDigits: 1 });
    const formatSeconds = new Intl.NumberFormat(locale, { style: 'unit', unit: 'second', maximumFractionDigits: 1 });
    const describe = (match: (typeof matches)[number]) => {
        if (loading) return text.checking;
        if (!match) return incomplete ? text.unknown : text.none;
        const kind = text.sources[match.record.kind];
        const record = match.record.name ? fillTemplate(text.named, { kind, name: match.record.name }) : kind;
        const gap = match.gap < 60_000 ? formatSeconds.format(match.gap / 1000) : formatMinutes.format(match.gap / 60_000);
        return fillTemplate(text.probably, { record, gap });
    };
    return <>
        <div className='recap-field'>
            <label htmlFor={fieldId}>{text.window}</label>
            <select id={fieldId} value={minutes} onChange={event => setMinutes(Number(event.target.value))}>
                {windows.map(window => <option key={window} value={window}>{formatMinutes.format(window)}</option>)}
            </select>
        </div>
        {incomplete && <p className='recap-text'>{text.incomplete}</p>}
        <NativeCardTable aria-label={text.title} layout='scroll'>
            <thead><tr><th scope='col'>{text.file}</th><th scope='col'>{text.modified}</th><th scope='col'>{text.match}</th></tr></thead>
            <tbody>{report.files.map((file, index) => <tr key={file.name}>
                <th scope='row'><bdi>{file.name}</bdi></th>
                <td><time dateTime={new Date(file.modifiedAt).toISOString()}>{formatAt(file.modifiedAt)}</time></td>
                <td>{describe(matches[index])}</td>
            </tr>)}</tbody>
        </NativeCardTable>
    </>;
};
