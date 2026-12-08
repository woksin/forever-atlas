// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef, useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Dialog, DialogInitialFocus } from '@cratis/components/Dialogs';
import { Button, Checkbox } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { defaultEquipmentAuditPreferences, readStoredEquipmentAuditPreferences } from '../../../Characters/Equipment/Audit/equipmentPreferences';
import { useSelectedMarket } from '../../../Market/useSelectedMarket';
import { renderSnapshot, type SnapshotDocument, type SnapshotSectionKey } from './renderSnapshot';
import { snapshotText } from './snapshotText';
import './HtmlSnapshotDownload.css';

const defaultSections = { today: true, agenda: true, loginRoute: true, shopping: true, raidPrep: true } satisfies Record<SnapshotSectionKey, boolean>;
const sections = Object.keys(defaultSections) as SnapshotSectionKey[];

const saveHtml = (html: string) => {
    const url = URL.createObjectURL(new Blob([html], { type: 'text/html;charset=utf-8' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = 'forever-atlas-snapshot.html';
    document.body.append(link);
    try {
        link.click();
    } finally {
        link.remove();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    }
};

interface SnapshotDialogProps {
    workspaceId: Guid;
    marketKey: string;
    onClose: () => void;
}

const SnapshotDialog = ({ workspaceId, marketKey, onClose }: SnapshotDialogProps) => {
    const text = useTranslation(snapshotText);
    const locale = useLocale()?.locale ?? 'en';
    const [selected, setSelected] = useState<Record<SnapshotSectionKey, boolean>>(defaultSections);
    const [includeGoldAndLedger, setIncludeGoldAndLedger] = useState(false);
    const [includeCharacterNames, setIncludeCharacterNames] = useState(false);
    const [html, setHtml] = useState<string>();
    const [state, setState] = useState<'idle' | 'saving' | 'failed'>('idle');
    const pending = useRef<AbortController | null>(null);
    useEffect(() => () => pending.current?.abort(), []);

    const preview = async () => {
        if (pending.current) return;
        const controller = new AbortController();
        pending.current = controller;
        setState('saving');
        try {
            const id = workspaceId.toString();
            const { repairThreshold } = readStoredEquipmentAuditPreferences(id) ?? defaultEquipmentAuditPreferences;
            const response = await fetch('/api/today/export/html-snapshot', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ workspaceId: id, marketKey, repairThreshold, ...selected, includeGoldAndLedger, includeCharacterNames }),
                mode: 'same-origin',
                redirect: 'error',
                cache: 'no-store',
                signal: controller.signal,
            });
            if (!response.ok) throw new Error();
            const snapshot: SnapshotDocument = await response.json();
            if (controller.signal.aborted) return;
            setHtml(renderSnapshot(snapshot, locale, includeGoldAndLedger));
            setState('idle');
        } catch {
            if (!controller.signal.aborted) setState('failed');
        } finally {
            pending.current = null;
        }
    };

    const toggleSection = (key: SnapshotSectionKey, checked: boolean) =>
        setSelected(previous => ({ ...previous, [key]: checked }));
    const busy = state === 'saving';
    const save = () => {
        if (!html) return;
        try {
            saveHtml(html);
            onClose();
        } catch {
            setState('failed');
        }
    };
    if (html) return (
        <Dialog title={text.preview} buttons={null} dismissable initialFocus={DialogInitialFocus.Content}
            closeAriaLabel={text.cancel} onClose={onClose}>
            <iframe srcDoc={html} sandbox='' title={text.preview} className='html-snapshot__preview' />
            {state === 'failed' && <div role='alert'><Message severity='error' text={text.failed} live={false} /></div>}
            <div className='html-snapshot__actions'>
                <Button variant='ghost' label={text.back} onClick={() => { setHtml(undefined); setState('idle'); }} />
                <Button label={text.download} onClick={save} />
            </div>
        </Dialog>
    );
    return (
        <Dialog title={text.dialog} buttons={null} isBusy={busy} dismissable initialFocus={DialogInitialFocus.Content}
            closeAriaLabel={text.cancel} onClose={onClose}>
            <p className='html-snapshot__text'>{text.choose}</p>
            <div className='html-snapshot__sections'>
                {sections.map(key => <Checkbox key={key} label={text.sections[key]} checked={selected[key]} disabled={busy} onChange={checked => toggleSection(key, checked)} />)}
            </div>
            <Checkbox label={text.includeGold} checked={includeGoldAndLedger} disabled={busy} onChange={setIncludeGoldAndLedger} />
            <Checkbox label={text.includeNames} checked={includeCharacterNames} disabled={busy} onChange={setIncludeCharacterNames} />
            {state === 'failed' && <div role='alert'><Message severity='error' text={text.failed} live={false} /></div>}
            {busy && <p role='status' className='html-snapshot__text'>{text.saving}</p>}
            <div className='html-snapshot__actions'>
                <Button variant='ghost' label={text.cancel} onClick={onClose} />
                <Button label={text.preview} onClick={preview} disabled={busy || (!includeGoldAndLedger && !Object.values(selected).some(Boolean))} />
            </div>
        </Dialog>
    );
};

export const HtmlSnapshotDownload = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(snapshotText);
    const { selected: market, isLoading } = useSelectedMarket();
    const [open, setOpen] = useState(false);
    return <>
        <div className='html-snapshot__open'><Button size='small' variant='outline' disabled={isLoading} label={text.open} onClick={() => setOpen(true)} /></div>
        {open && <SnapshotDialog workspaceId={workspaceId} marketKey={market?.key ?? 'default'} onClose={() => setOpen(false)} />}
    </>;
};
