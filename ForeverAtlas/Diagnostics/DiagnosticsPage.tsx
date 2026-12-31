// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { diagnosticsText } from './diagnosticsText';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { BundleRequestError, SupportBundle, buildBundle, readHealth, saveBundle } from './diagnosticsApi';
import { CrashReportsPanel } from './Crashes/Reports/CrashReportsPanel';
import './DiagnosticsPage.css';
import '../Agenda/agenda.css';

/** A longer list starts closed, so one check does not push the others off the screen. */
const longestOpenList = 5;
const instant = /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}/;

/** The name of a check or field; one without a translation is spelled out from its key. */
const useLabel = () => {
    const labels: Partial<Record<string, string>> = useTranslation(diagnosticsText).labels;
    return (key: string) => labels[key] ?? key.replace(/([A-Z])/g, ' $1').replace(/^./, first => first.toUpperCase());
};

const Value = ({ value }: { value: unknown }) => {
    const text = useTranslation(diagnosticsText);
    const format = useMessageFormat();
    const label = useLabel();
    if (value === null || value === undefined) return <>{text.none}</>;
    if (typeof value === 'boolean') return <>{value ? text.yes : text.no}</>;
    if (Array.isArray(value)) {
        if (value.length === 0) return <>{text.none}</>;
        const list = <div className='diagnostics-page__nested'>{value.map((item, index) => <div key={index}><Value value={item} /></div>)}</div>;
        return value.length <= longestOpenList ? list
            : <details><summary className='diagnostics-page__summary'>{format.fill(text.showAll, { count: value.length })}</summary>{list}</details>;
    }
    if (typeof value === 'object') {
        return <div className='diagnostics-page__nested'>{Object.entries(value).map(([key, inner]) =>
            <div key={key} className='diagnostics-page__entry'>{label(key)}: <Value value={inner} /></div>)}</div>;
    }
    if (typeof value === 'string' && instant.test(value) && !Number.isNaN(Date.parse(value))) {
        return <time dateTime={value}>{format.instant(value)}</time>;
    }
    return <>{String(value)}</>;
};

export const DiagnosticsPage = () => {
    const text = useTranslation(diagnosticsText);
    const format = useMessageFormat();
    const label = useLabel();
    const [health, setHealth] = useState<Record<string, unknown>>();
    const [failed, setFailed] = useState(false);
    const [bundle, setBundle] = useState<SupportBundle>();
    const [message, setMessage] = useState<string>();
    const [attachments, setAttachments] = useState<string[]>([]);
    const bundleRequest = useRef<AbortController | undefined>(undefined);

    useEffect(() => {
        const controller = new AbortController();
        readHealth(controller.signal).then(setHealth, () => { if (!controller.signal.aborted) setFailed(true); });
        return () => {
            controller.abort();
            bundleRequest.current?.abort();
        };
    }, []);

    const changeAttachments = (ids: string[]) => {
        bundleRequest.current?.abort();
        setBundle(undefined);
        setMessage(undefined);
        setAttachments(ids);
    };
    const preview = () => {
        setMessage(undefined);
        bundleRequest.current?.abort();
        setBundle(undefined);
        const controller = new AbortController();
        bundleRequest.current = controller;
        buildBundle(controller.signal, attachments).then(
            value => { if (!controller.signal.aborted) setBundle(value); },
            (error: Error) => { if (!controller.signal.aborted) setMessage(error instanceof BundleRequestError ? format.fill(text.bundle.buildFailed, { status: error.status }) : error.message); });
    };
    const save = () => bundle && saveBundle(bundle)
        .then(() => setMessage(text.saved), (error: Error) => setMessage(error.message));

    return (
        <div className='diagnostics-page'>
            <h1 className='diagnostics-page__title'>{text.title}</h1>
            {failed && <div role='alert'><Message severity='warn' text={text.unavailable} live={false} /></div>}
            {!health && !failed && <p role='status' className='diagnostics-page__status'>{text.running}</p>}
            {health && Object.entries(health).map(([key, value]) => (
                <section key={key}>
                    <h2 className='diagnostics-page__heading'>{label(key)}</h2>
                    <Value value={value} />
                </section>
            ))}
            <CrashReportsPanel attachments={attachments} changeAttachments={changeAttachments} />
            <Surface as='section' className='diagnostics-page__bundle agenda-panel'>
                <h2 className='diagnostics-page__heading'>{text.bundle.title}</h2>
                <p className='diagnostics-page__note'>
                    {text.bundle.redaction}
                </p>
                <div className='diagnostics-page__actions'><Button variant='outline' onClick={preview}>{text.bundle.preview}</Button></div>
                {bundle && <>
                    <ul aria-label={text.bundle.previewAria}>
                        {bundle.files.map(file => <li key={file}><code>{file}</code></li>)}
                    </ul>
                    {!bundle.recorded && <p className='diagnostics-page__not-recorded'>{text.bundle.notRecorded}</p>}
                    <div className='diagnostics-page__actions'><Button onClick={save}>{text.bundle.download}</Button></div>
                </>}
                {message && <Message severity='info' text={message} />}
            </Surface>
        </div>
    );
};
