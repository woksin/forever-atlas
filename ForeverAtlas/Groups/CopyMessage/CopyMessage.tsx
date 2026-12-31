// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { copyMessageText } from './copyMessageText';
import './CopyMessage.css';

/** One message to read, select or copy. It stays visible, so a failed copy can be done by hand. */
export const CopyMessage = ({ title, message, copyLabel }: { title: string; message: string; copyLabel: string }) => {
    const text = useTranslation(copyMessageText);
    const [result, setResult] = useState<{ message: string; failed: boolean }>();

    const copy = async () => {
        try {
            await navigator.clipboard.writeText(message);
            setResult({ message, failed: false });
        } catch {
            setResult({ message, failed: true });
        }
    };

    return (
        <section className='agenda-stack agenda-stack--tight'>
            <h2 className='agenda-heading'>{title}</h2>
            <p className='agenda-text agenda-wrap copy-message__text'>{message}</p>
            <div className='agenda-inline'>
                <Button variant='outline' onClick={copy}>{copyLabel}</Button>
                <span className='agenda-text' role='status'>{result?.message === message && (result.failed ? text.copyFailed : text.copied)}</span>
            </div>
        </section>
    );
};
