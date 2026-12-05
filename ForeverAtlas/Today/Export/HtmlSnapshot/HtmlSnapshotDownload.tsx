// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef, useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Dialog, DialogInitialFocus } from '@cratis/components/Dialogs';
import { Alert, Box, Button, Checkbox, FormControlLabel, FormGroup, Typography } from '@mui/material';
import type { Guid } from '@cratis/fundamentals';
import { readEquipmentAuditPreferences } from '../../../Characters/Equipment/Audit/equipmentPreferences';
import { useSelectedMarket } from '../../../Market/useSelectedMarket';
import { renderSnapshot, type SnapshotDocument, type SnapshotSectionKey } from './renderSnapshot';
import { snapshotText } from './snapshotText';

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
    const [state, setState] = useState<'idle' | 'saving' | 'failed'>('idle');
    const pending = useRef<AbortController | null>(null);
    useEffect(() => () => pending.current?.abort(), []);

    const save = async () => {
        if (pending.current) return;
        const controller = new AbortController();
        pending.current = controller;
        setState('saving');
        setIncludeGoldAndLedger(false);
        try {
            const id = workspaceId.toString();
            const { repairThreshold } = readEquipmentAuditPreferences(id);
            const response = await fetch('/api/today/export/html-snapshot', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ workspaceId: id, marketKey, repairThreshold, ...selected, includeGoldAndLedger }),
                mode: 'same-origin',
                redirect: 'error',
                cache: 'no-store',
                signal: controller.signal,
            });
            if (!response.ok) throw new Error();
            const snapshot: SnapshotDocument = await response.json();
            if (controller.signal.aborted) return;
            saveHtml(renderSnapshot(snapshot, locale, includeGoldAndLedger));
            onClose();
        } catch {
            if (!controller.signal.aborted) setState('failed');
        } finally {
            pending.current = null;
        }
    };

    const toggleSection = (key: SnapshotSectionKey, checked: boolean) =>
        setSelected(previous => ({ ...previous, [key]: checked }));
    const busy = state === 'saving';
    return (
        <Dialog title={text.dialog} buttons={null} isBusy={busy} dismissable initialFocus={DialogInitialFocus.Content}
            closeAriaLabel={text.cancel} onClose={onClose}>
            <Typography>{text.choose}</Typography>
            <FormGroup>
                {sections.map(key => <FormControlLabel key={key} label={text.sections[key]} control={
                    <Checkbox checked={selected[key]} disabled={busy} onChange={event => toggleSection(key, event.target.checked)} />
                } />)}
            </FormGroup>
            <FormControlLabel label={text.includeGold} control={
                <Checkbox checked={includeGoldAndLedger} disabled={busy} onChange={event => setIncludeGoldAndLedger(event.target.checked)} />
            } />
            {state === 'failed' && <Alert severity='error'>{text.failed}</Alert>}
            {busy && <Typography role='status'>{text.saving}</Typography>}
            <Box sx={{ display: 'flex', gap: 1, justifyContent: 'flex-end', mt: 1 }}>
                <Button onClick={onClose}>{text.cancel}</Button>
                <Button variant='contained' onClick={save} disabled={busy || (!includeGoldAndLedger && !Object.values(selected).some(Boolean))}>
                    {text.download}
                </Button>
            </Box>
        </Dialog>
    );
};

export const HtmlSnapshotDownload = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(snapshotText);
    const { selected: market, isLoading } = useSelectedMarket();
    const [open, setOpen] = useState(false);
    return <>
        <Button size='small' variant='outlined' sx={{ alignSelf: 'start' }} disabled={isLoading} onClick={() => setOpen(true)}>{text.open}</Button>
        {open && <SnapshotDialog workspaceId={workspaceId} marketKey={market?.key ?? 'default'} onClose={() => setOpen(false)} />}
    </>;
};
