// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Component, PropsWithChildren, ReactNode, useEffect } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { diagnosticsText } from '../../diagnosticsText';
import { BrowserCrashSource, recordBrowserCrash } from '../crashApi';
import './CrashCapture.css';

const standardErrors = new Set(['TypeError', 'RangeError', 'ReferenceError', 'SyntaxError', 'URIError', 'EvalError', 'AggregateError']);
const category = (reason: unknown): string => {
    if (!(reason instanceof Error)) return 'Error';
    const name = reason.name;
    return standardErrors.has(name) ? name : 'Error';
};

let reporting = false;
let nextReportAt = 0;
const capture = (source: BrowserCrashSource, error: unknown) => {
    if (reporting || performance.now() < nextReportAt) return;
    reporting = true;
    nextReportAt = performance.now() + 1000;
    // No error data is sent until the current local preference has been read. Never generate a new unhandled rejection.
    void recordBrowserCrash(source, () => category(error)).catch(() => undefined).finally(() => { reporting = false; });
};

class CrashBoundary extends Component<PropsWithChildren<{ fallback: ReactNode }>, { failed: boolean }> {
    state = { failed: false };

    static getDerivedStateFromError() { return { failed: true }; }

    componentDidCatch(error: unknown) { capture('react', error); }

    render() { return this.state.failed ? this.props.fallback : this.props.children; }
}

/** Captures React render errors and unhandled runtime errors without changing the browser's default handling. */
export const CrashCapture = ({ children }: PropsWithChildren) => {
    const { crashes: text } = useTranslation(diagnosticsText);
    useEffect(() => {
        const onError = (event: ErrorEvent) => capture('window-error', event.error);
        const onRejection = (event: PromiseRejectionEvent) => capture('unhandled-rejection', event.reason);
        window.addEventListener('error', onError);
        window.addEventListener('unhandledrejection', onRejection);
        return () => {
            window.removeEventListener('error', onError);
            window.removeEventListener('unhandledrejection', onRejection);
        };
    }, []);

    return <CrashBoundary fallback={<div className='crash-capture__fallback'>
        <div role='alert'><Message severity='error' text={text.renderFailed} live={false} /></div>
        <Button variant='ghost' onClick={() => window.location.reload()}>{text.reloadApp}</Button>
    </div>}>
        {children}
    </CrashBoundary>;
};
