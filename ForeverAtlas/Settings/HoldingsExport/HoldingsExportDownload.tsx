// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext, useEffect, useRef, useState } from 'react';
import { ArcContext, useTranslation } from '@cratis/arc.react';
import { Button, Checkbox } from '@cratis/components/Common';
import { Dialog, DialogInitialFocus } from '@cratis/components/Dialogs';
import { Message } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { formatHoldingsCsv, holdingsColumns, type HoldingsColumn, type HoldingsDataset } from './holdingsCsv';
import { holdingsExportText } from './holdingsExportText';
import { readHoldingsRows } from './readHoldingsRows';
import './HoldingsExportDownload.css';

const datasets = Object.keys(holdingsColumns) as HoldingsDataset[];

const download = ({ fileName, content }: ReturnType<typeof formatHoldingsCsv>) => {
    const url = URL.createObjectURL(new Blob([content], { type: 'text/csv;charset=utf-8' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    try {
        document.body.append(link);
        link.click();
    } finally {
        link.remove();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    }
};

const HoldingsExportDialog = ({ workspaceId, onClose }: { workspaceId: Guid; onClose: () => void }) => {
    const text = useTranslation(holdingsExportText);
    const { clientFactory } = useContext(ArcContext);
    const [dataset, setDataset] = useState<HoldingsDataset>('roster');
    const [excluded, setExcluded] = useState<ReadonlySet<HoldingsColumn>>(() => new Set());
    const [status, setStatus] = useState<'idle' | 'loading' | 'failed' | 'empty'>('idle');
    const active = useRef<AbortController | null>(null);
    useEffect(() => () => active.current?.abort(), []);

    const columns = holdingsColumns[dataset];
    const selected = new Set<HoldingsColumn>(columns.filter(column => !excluded.has(column)));
    const busy = status === 'loading';
    const canDownload = !busy && clientFactory && selected.size > 0;
    const chooseDataset = (value: HoldingsDataset) => {
        setDataset(value);
        setExcluded(new Set());
        setStatus('idle');
    };
    const chooseColumn = (column: HoldingsColumn, checked: boolean) => setExcluded(current => {
        const next = new Set(current);
        if (checked) next.delete(column);
        else next.add(column);
        return next;
    });
    const exportDataset = async () => {
        if (!canDownload || active.current) return;
        const request = new AbortController();
        active.current = request;
        setStatus('loading');
        try {
            const rows = await readHoldingsRows(clientFactory, workspaceId, dataset, request.signal);
            if (request.signal.aborted) return;
            download(formatHoldingsCsv(dataset, rows, selected, new Date()));
            setStatus(rows.length ? 'idle' : 'empty');
        } catch {
            if (!request.signal.aborted) setStatus('failed');
        } finally {
            active.current = null;
        }
    };

    const buttons = <>
        <Button variant='ghost' label={text.close} onClick={onClose} />
        <Button label={text.download} disabled={!canDownload} onClick={exportDataset} />
    </>;
    return (
        <Dialog title={text.title} width='min(560px, 100%)' buttons={buttons} initialFocus={DialogInitialFocus.Content}
            showCloseButton={false} dismissable onCancel={() => { onClose(); return true; }}>
            <p>{text.description}</p>
            <LabeledDropdown label={text.dataset} value={dataset} onChange={chooseDataset} disabled={busy}
                options={datasets.map(value => ({ value, label: text.datasets[value] }))} />
            <fieldset className='holdings-export__columns' disabled={busy}>
                <legend>{text.columns}</legend>
                {columns.map(column => <Checkbox key={column} label={text.labels[column]} checked={selected.has(column)}
                    onChange={checked => chooseColumn(column, checked)} />)}
            </fieldset>
            {(status === 'failed' || !clientFactory) && <Message severity='error'>{text.failed}</Message>}
            {busy && <p role='status'>{text.loading}</p>}
            {status === 'empty' && <p role='status'>{text.empty}</p>}
        </Dialog>
    );
};

export const HoldingsExportDownload = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(holdingsExportText);
    const [open, setOpen] = useState(false);
    return (
        <>
            <Button variant='outline' label={text.title} onClick={() => setOpen(true)} />
            {open && <HoldingsExportDialog workspaceId={workspaceId} onClose={() => setOpen(false)} />}
        </>
    );
};
