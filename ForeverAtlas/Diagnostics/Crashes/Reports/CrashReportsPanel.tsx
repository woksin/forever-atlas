// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import { Alert, Box, Button, FormControlLabel, List, ListItemButton, Stack, Switch, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { saveDiagnosticsFile } from '../../diagnosticsApi';
import { diagnosticsText } from '../../diagnosticsText';
import { CrashReports, deleteCrashReports, readCrashReports, setCrashReporting } from '../crashApi';

type Props = { attachments: string[]; changeAttachments: (ids: string[]) => void };

export const CrashReportsPanel = ({ attachments, changeAttachments }: Props) => {
    const { crashes: text } = useTranslation(diagnosticsText);
    const { instant } = useMessageFormat();
    const [confirm] = useConfirmationDialog();
    const [state, setState] = useState<CrashReports>();
    const [viewId, setViewId] = useState<string>();
    const [busy, setBusy] = useState(false);
    const [failed, setFailed] = useState(false);
    const [unreadable, setUnreadable] = useState(false);
    const [copied, setCopied] = useState(false);

    const report = state?.reports.find(item => item.id === viewId);
    const attached = report !== undefined && attachments.includes(report.id);

    useEffect(() => {
        const controller = new AbortController();
        readCrashReports(controller.signal).then(setState, () => { if (!controller.signal.aborted) setUnreadable(true); });
        return () => controller.abort();
    }, []);

    const run = async (action: () => Promise<void>) => {
        setBusy(true);
        setFailed(false);
        setCopied(false);
        try { await action(); }
        catch { setFailed(true); }
        finally { setBusy(false); }
    };

    const refresh = () => run(async () => {
        setUnreadable(false);
        let next: CrashReports;
        try { next = await readCrashReports(); }
        catch { setUnreadable(true); throw new Error('Crash report store unreadable'); }
        setState(next);
        const available = new Set(next.reports.map(item => item.id));
        const retained = attachments.filter(id => available.has(id));
        if (retained.length !== attachments.length) changeAttachments(retained);
        if (viewId && !available.has(viewId)) setViewId(undefined);
    });

    const setEnabled = (enabled: boolean) => run(async () => {
        await setCrashReporting(enabled);
        setState(current => current && { ...current, enabled });
    });

    const remove = (id?: string) => run(async () => {
        const result = await confirm(id ? text.delete : text.clear, id ? text.confirmDelete : text.confirmClear, DialogButtons.YesNo);
        if (result !== DialogResult.Yes) return;
        await deleteCrashReports(id);
        if (unreadable && id === undefined) {
            setState(await readCrashReports());
            setUnreadable(false);
        }
        changeAttachments(id === undefined ? [] : attachments.filter(attachment => attachment !== id));
        setState(current => current && { ...current, reports: id === undefined ? [] : current.reports.filter(item => item.id !== id) });
        if (id === undefined || id === viewId) setViewId(undefined);
    });

    return <Stack component='section' gap={1.5}>
        <Typography variant='h2' component='h2' sx={{ fontSize: 18 }}>{text.title}</Typography>
        <Typography color='text.secondary'>{text.description}</Typography>
        <Box><FormControlLabel label={text.optIn} control={<Switch checked={state?.enabled ?? false}
            disabled={busy || state === undefined} onChange={event => { void setEnabled(event.target.checked); }} />} /></Box>
        <Stack direction='row' gap={1} flexWrap='wrap'>
            <Button disabled={busy} onClick={() => { void refresh(); }}>{text.refresh}</Button>
            <Button color='error' disabled={busy || (!unreadable && !state?.reports.length)} onClick={() => { void remove(); }}>{text.clear}</Button>
        </Stack>
        {state?.reports.length === 0 && <Typography color='text.secondary'>{text.empty}</Typography>}
        {!!state?.reports.length && <List dense sx={{ maxHeight: 240, overflow: 'auto' }} aria-label={text.title}>
            {state.reports.map(item => <ListItemButton key={item.id} disabled={busy} selected={viewId === item.id}
                aria-pressed={viewId === item.id} component='button' sx={{ width: '100%' }} onClick={() => { setViewId(item.id); setCopied(false); }}>
                {instant(item.capturedAt)} — {text.sources[item.source]}
                {attachments.includes(item.id) ? ` — ${text.attached}` : ''}
            </ListItemButton>)}
        </List>}
        {report && <>
            <Box component='pre' role='region' aria-label={text.preview} tabIndex={0}
                sx={{ maxHeight: 300, overflow: 'auto', p: 1, border: 1, borderColor: 'divider', fontSize: 12, whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>{report.text}</Box>
            <Stack direction='row' gap={1} flexWrap='wrap'>
                <Button disabled={busy} onClick={() => { void run(async () => { await navigator.clipboard.writeText(report.text); setCopied(true); }); }}>{text.copy}</Button>
                <Button disabled={busy} onClick={() => saveDiagnosticsFile(report.text, 'forever-atlas-crash-report.json')}>{text.save}</Button>
                <Button disabled={busy} onClick={() => changeAttachments(attached ? attachments.filter(id => id !== report.id) : [...attachments, report.id])}>
                    {attached ? text.detach : text.attach}
                </Button>
                <Button color='error' disabled={busy} onClick={() => { void remove(report.id); }}>{text.delete}</Button>
            </Stack>
        </>}
        {copied && <Alert severity='success' role='status'>{text.copied}</Alert>}
        {unreadable && <Alert severity='warning'>{text.unreadable}</Alert>}
        {failed && !unreadable && <Alert severity='warning'>{text.unavailable}</Alert>}
    </Stack>;
};
