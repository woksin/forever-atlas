// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import type { Guid } from '@cratis/fundamentals';
import { Accordion, AccordionDetails, AccordionSummary, Alert, Button, Paper, Stack, Typography } from '@mui/material';
import { QueryState } from '../../Design/QueryState';
import { useCommandRunner } from '../../Design/useCommandRunner';
import { useItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useWantedItems } from '../../Market/Watchlist/ListingWantedItems/useWantedItems';
import { useNow } from '../useNow';
import type { PrepWindow } from './Listing/Listing';
import { PrepWindowCards } from './Listing/PrepWindowCards';
import { prepEndsAt, usePrepWindows } from './Listing/usePrepWindows';
import { PrepWindowForm } from './PrepWindowForm';
import { RemovePrepWindow } from './Removing/Removing';
import { prepWindowText } from './prepWindowText';

interface Props {
    workspaceId: Guid;
    now: Date;
}

const openWindows = (windows: readonly PrepWindow[], now: Date) => windows
    .filter(window => prepEndsAt(window) > now.getTime())
    .sort((left, right) => new Date(left.details.startsAt).getTime() - new Date(right.details.startsAt).getTime());

const Editor = ({ workspaceId, window, now, onClose }: Props & { window?: PrepWindow; onClose: () => void }) => {
    const { result, rows } = useWantedItems(workspaceId);
    const names = useItemNames(workspaceId);
    const wantedIds = result.isSuccess && result.isAuthorized ? [...new Set(rows.map(row => row.wanted.itemId))] : [];
    return <PrepWindowForm workspaceId={workspaceId} window={window} wantedIds={wantedIds} names={names} now={now} onCancel={onClose} onSaved={onClose} />;
};

export const PrepWindowsPanel = ({ workspaceId, now }: Props) => {
    const text = useTranslation(prepWindowText);
    const format = useMessageFormat();
    const { result, windows } = usePrepWindows(workspaceId);
    const [form, setForm] = useState<PrepWindow | 'new'>();
    const [confirm] = useConfirmationDialog();
    const [remove, setRemove] = RemovePrepWindow.use();
    const runner = useCommandRunner(text.removeFailed);
    const active = openWindows(windows, now);
    const ended = windows.filter(window => prepEndsAt(window) <= now.getTime());

    const removeWindow = async (window: PrepWindow) => {
        const agreed = await confirm(text.removeTitle, format.fill(text.removeBody, { title: window.details.title }), DialogButtons.YesNo);
        if (agreed !== DialogResult.Yes || runner.busy) return;
        const removed = await runner.run(() => {
            setRemove({ workspaceId, windowId: window.id });
            return remove.execute();
        });
        if (removed && form !== 'new' && form?.id === window.id) setForm(undefined);
    };

    const controls = (window: PrepWindow) => <Stack direction='row' spacing={1} className='atlas-no-print'>
        <Button size='small' disabled={runner.busy || !!form} onClick={() => setForm(window)}>{text.edit}</Button>
        <Button size='small' disabled={runner.busy || !!form} onClick={() => void removeWindow(window)}>{text.remove}</Button>
    </Stack>;

    return <Paper component='section' id='event-prep' aria-labelledby='event-prep-title' variant='outlined' sx={{ p: { xs: 1.5, sm: 2 } }}>
        <Stack spacing={1.5}>
            <Typography component='h2' variant='h2' id='event-prep-title'>{text.heading}</Typography>
            <Typography color='text.secondary'>{text.description}</Typography>
            {!form && <Button size='small' variant='outlined' className='atlas-no-print' sx={{ alignSelf: 'start' }}
                disabled={runner.busy} onClick={() => setForm('new')}>{text.add}</Button>}
            {form && <Editor workspaceId={workspaceId} now={now} window={form === 'new' ? undefined : form} onClose={() => setForm(undefined)} />}
            {runner.errors.map((message, index) => <Alert key={index} severity='error'>{message}</Alert>)}
            <QueryState {...result} isEmpty={active.length === 0} emptyMessage={text.empty}>
                <PrepWindowCards workspaceId={workspaceId} windows={active} now={now} controls={controls} />
            </QueryState>
            {ended.length > 0 && <Accordion variant='outlined' className='atlas-no-print' disableGutters>
                <AccordionSummary>{text.ended}</AccordionSummary>
                <AccordionDetails><Stack spacing={1}>
                    {ended.map(window => <Stack key={String(window.id)} spacing={0.5}>
                        <Typography>{window.details.title} · {format.instant(window.details.endsAt)}</Typography>
                        {controls(window)}
                    </Stack>)}
                </Stack></AccordionDetails>
            </Accordion>}
        </Stack>
    </Paper>;
};

export const PrepWindowsTodayCard = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(prepWindowText);
    const now = useNow();
    const { windows } = usePrepWindows(workspaceId);
    const active = openWindows(windows, now);
    if (!active.length) return null;
    return <Paper component='section' aria-labelledby='today-event-prep-title' variant='outlined' sx={{ p: { xs: 1.5, sm: 2 } }}>
        <Stack spacing={1}>
            <Typography component='h2' variant='h2' id='today-event-prep-title'>{text.heading}</Typography>
            <PrepWindowCards workspaceId={workspaceId} windows={active} now={now} />
            <Button size='small' component={Link} to={`/agenda?workspace=${workspaceId}#event-prep`} sx={{ alignSelf: 'start' }}>{text.goToAgenda}</Button>
        </Stack>
    </Paper>;
};
