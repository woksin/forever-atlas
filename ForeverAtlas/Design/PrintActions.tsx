// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, TextArea } from '@cratis/components/Common';
import { ExportAudience, ExportNotice, ShareableTextPreview } from '../Exporting/ExportNotice';
import { printText } from './printText';
import './Primitives.css';

/**
 * "Print" and "Copy as text" for one screen. The text is the screen's own figures with their ages and labels.
 * Omit `text` to offer printing only (the screen already has its own text export). The bar itself is not printed.
 */
export const PrintActions = ({ audience, text, print = true, onCopyFailure }: {
    audience: ExportAudience; text?: string; print?: boolean; onCopyFailure?: (failed: boolean) => void;
}) => {
    const labels = useTranslation(printText);
    const [status, setStatus] = useState<'copied' | 'copyFailed'>();
    const copy = async () => {
        try {
            await navigator.clipboard.writeText(text ?? '');
            setStatus('copied');
            onCopyFailure?.(false);
        } catch {
            setStatus('copyFailed');
            onCopyFailure?.(true);
        }
    };
    return (
        <div className='atlas-no-print atlas-print-actions'>
            <ExportNotice audience={audience} />
            {audience === ExportAudience.Shareable && text && <ShareableTextPreview value={text} />}
            <div className='atlas-print-actions__buttons'>
                {print && <Button size='small' variant='outline' label={labels.print} onClick={() => window.print()} />}
                {text !== undefined && <Button size='small' variant='outline' disabled={!text} label={labels.copyText} onClick={copy} />}
            </div>
            {print && <span className='atlas-text-caption atlas-text-secondary'>{labels.hint}</span>}
            {status && <p role='status' className='atlas-text-body'>{status === 'copyFailed' && audience === ExportAudience.Shareable ? labels.copyPreviewFailed : labels[status]}</p>}
            {status === 'copyFailed' && audience === ExportAudience.Private && text && <TextArea className='atlas-copy-fallback atlas-print-actions__fallback' aria-label={labels.textLabel} rows={8} readOnly value={text} />}
        </div>
    );
};
