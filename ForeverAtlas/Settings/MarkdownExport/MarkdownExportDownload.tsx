// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Checkbox } from '@cratis/components/Common';
import { Dialog, DialogInitialFocus } from '@cratis/components/Dialogs';
import { Message } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { goalTreeText } from '../../Goals/Tree/goalTreeText';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { formatMarkdownExport, type MarkdownFile } from './markdownExport';
import type { MarkdownExportEntry } from './MarkdownExportEntry';
import { markdownExportText } from './markdownExportText';
import { useMarkdownExportEntries } from './useMarkdownExportEntries';
import './MarkdownExportDownload.css';

const download = (file: MarkdownFile) => {
    const url = URL.createObjectURL(new Blob([file.content], { type: 'text/markdown;charset=utf-8' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = file.fileName;
    link.click();
    window.setTimeout(() => URL.revokeObjectURL(url), 1000);
};

interface PrivateItemsProps {
    entries: readonly MarkdownExportEntry[];
    included: ReadonlySet<string>;
    onChange: (id: string, checked: boolean) => void;
}

const PrivateItems = ({ entries, included, onChange }: PrivateItemsProps) => {
    const text = useTranslation(markdownExportText);
    const { fill } = useMessageFormat();
    const privateEntries = entries.filter(entry => entry.isPrivate);
    if (!privateEntries.length) return null;
    return (
        <fieldset className='markdown-export__private'>
            <legend>{text.privateItems}</legend>
            {privateEntries.map(entry => (
                <Checkbox key={entry.id} checked={included.has(entry.id)} onChange={checked => onChange(entry.id, checked)}
                    label={fill(text.pickNote, {
                        group: entry.group.title,
                        title: entry.title,
                        date: entry.date ?? text.dateNotRecorded,
                        excerpt: entry.body?.replace(/\s+/g, ' ').trim().slice(0, 80) ?? '',
                    })} />
            ))}
        </fieldset>
    );
};

const MarkdownExportDialog = ({ workspaceId, onClose }: { workspaceId: Guid; onClose: () => void }) => {
    const text = useTranslation(markdownExportText);
    const goalText = useTranslation(goalTreeText);
    const { entries, failed, loading } = useMarkdownExportEntries(workspaceId);
    const [includedPrivateIds, setIncludedPrivateIds] = useState<ReadonlySet<string>>(() => new Set());
    const [fileName, setFileName] = useState('');
    const files = formatMarkdownExport(entries, { includedPrivateIds, dateNotRecorded: text.dateNotRecorded, nextSteps: goalText.node.nextSteps });
    const file = files.find(candidate => candidate.fileName === fileName) ?? files[0];
    const include = (id: string, checked: boolean) => setIncludedPrivateIds(current => {
        const next = new Set(current);
        if (checked) next.add(id);
        else next.delete(id);
        return next;
    });
    const buttons = (
        <>
            <Button variant='ghost' label={text.close} onClick={onClose} />
            <Button label={text.download} disabled={!file} onClick={() => file && download(file)} />
        </>
    );

    return (
        <Dialog title={text.title} width='min(720px, 100%)' buttons={buttons} initialFocus={DialogInitialFocus.Content}
            showCloseButton={false} dismissable onCancel={() => { onClose(); return true; }}>
            <p>{text.description}</p>
            {failed && <Message severity='error'>{text.failed}</Message>}
            {!failed && loading && <p role='status'>{text.loading}</p>}
            <PrivateItems entries={entries} included={includedPrivateIds} onChange={include} />
            {!failed && !loading && !file && <p role='status'>{text.empty}</p>}
            {file && <>
                <LabeledDropdown label={text.file} value={file.fileName} onChange={setFileName}
                    options={files.map(({ fileName }) => ({ value: fileName, label: fileName }))} />
                <pre className='markdown-export__preview' tabIndex={0} aria-label={text.preview}>{file.content}</pre>
            </>}
        </Dialog>
    );
};

export const MarkdownExportDownload = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(markdownExportText);
    const [openFor, setOpenFor] = useState('');
    const id = workspaceId.toString();
    return (
        <>
            <Button variant='outline' label={text.title} onClick={() => setOpenFor(id)} />
            {openFor === id && <MarkdownExportDialog key={id} workspaceId={workspaceId} onClose={() => setOpenFor('')} />}
        </>
    );
};
