// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { ShareableTextPreview } from '../../Exporting/ExportNotice';
import { nightPickerText } from './nightPickerText';

/** The question to copy to a chat. Nothing is sent. */
export const CopyQuestion = ({ question }: { question: string }) => {
    const text = useTranslation(nightPickerText);
    const [copied, setCopied] = useState<{ question: string; status: string }>();
    const copy = async () => {
        try {
            await navigator.clipboard.writeText(question);
            setCopied({ question, status: text.copied });
        } catch {
            setCopied({ question, status: text.copyFailed });
        }
    };
    return <details className='agenda-details'>
        <summary>{text.question}</summary>
        <div className='agenda-stack'>
            <ShareableTextPreview value={question} />
            <div><Button variant='outline' onClick={() => void copy()}>{text.copy}</Button></div>
            {copied?.question === question && <p role='status'>{copied.status}</p>}
        </div>
    </details>;
};
