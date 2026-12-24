// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import { useLocation } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import type { Guid } from '@cratis/fundamentals';
import { Button, Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { AtlasLinkButton } from '../../Design/AtlasLink';
import { QueryState } from '../../Design/QueryState';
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
import { PrepWindowsPanelViewModel } from './PrepWindowsPanelViewModel';
import '../agenda.css';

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

export const PrepWindowsPanel = withViewModel<PrepWindowsPanelViewModel, Props>(PrepWindowsPanelViewModel, ({ viewModel: runner, props: { workspaceId, now } }) => {
    const text = useTranslation(prepWindowText);
    const { hash, key } = useLocation();
    useEffect(() => {
        if (hash === '#event-prep') document.getElementById('event-prep')?.scrollIntoView();
    }, [hash, key]);
    const format = useMessageFormat();
    const { result, windows } = usePrepWindows(workspaceId);
    const [form, setForm] = useState<PrepWindow | 'new'>();
    const [confirm] = useConfirmationDialog();
    const [remove, setRemove] = RemovePrepWindow.use();
    const active = openWindows(windows, now);
    const ended = windows.filter(window => prepEndsAt(window) <= now.getTime());

    const removeWindow = async (window: PrepWindow) => {
        const agreed = await confirm(text.removeTitle, format.fill(text.removeBody, { title: window.details.title }), DialogButtons.YesNo);
        if (agreed !== DialogResult.Yes || runner.busy) return;
        const removed = await runner.remove(remove, setRemove, workspaceId, window.id, text.removeFailed);
        if (removed && form !== 'new' && form?.id === window.id) setForm(undefined);
    };

    const controls = (window: PrepWindow) => <div className='agenda-inline atlas-no-print'>
        <Button size='small' variant='ghost' disabled={runner.busy || !!form} onClick={() => setForm(window)}>{text.edit}</Button>
        <Button size='small' variant='ghost' disabled={runner.busy || !!form} onClick={() => void removeWindow(window)}>{text.remove}</Button>
    </div>;

    return <Surface as='section' id='event-prep' aria-labelledby='event-prep-title' className='agenda-panel'>
        <div className='agenda-stack'>
            <h2 className='agenda-heading' id='event-prep-title'>{text.heading}</h2>
            <p className='agenda-text agenda-secondary'>{text.description}</p>
            {!form && <Button size='small' variant='outline' className='atlas-no-print agenda-start'
                disabled={runner.busy} onClick={() => setForm('new')}>{text.add}</Button>}
            {form && <Editor workspaceId={workspaceId} now={now} window={form === 'new' ? undefined : form} onClose={() => setForm(undefined)} />}
            {runner.errors.map((message, index) => <div key={index} role='alert'><Message severity='error' text={message} live={false} /></div>)}
            <QueryState {...result} hasData={result.hasData} isEmpty={active.length === 0} emptyMessage={text.empty}>
                <PrepWindowCards workspaceId={workspaceId} windows={active} now={now} controls={controls} />
            </QueryState>
            {ended.length > 0 && <details className='agenda-details atlas-no-print'>
                <summary>{text.ended}</summary>
                <div className='agenda-stack agenda-stack--tight'>
                    {ended.map(window => <div key={String(window.id)} className='agenda-stack agenda-stack--tight'>
                        <p className='agenda-text'>{window.details.title} · {format.instant(window.details.endsAt)}</p>
                        {controls(window)}
                    </div>)}
                </div>
            </details>}
        </div>
    </Surface>;
});

export const PrepWindowsTodayCard = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(prepWindowText);
    const now = useNow();
    const { windows } = usePrepWindows(workspaceId);
    const active = openWindows(windows, now);
    if (!active.length) return null;
    return <Surface as='section' aria-labelledby='today-event-prep-title' className='agenda-panel'>
        <div className='agenda-stack agenda-stack--tight'>
            <h2 className='agenda-heading' id='today-event-prep-title'>{text.heading}</h2>
            <PrepWindowCards workspaceId={workspaceId} windows={active} now={now} />
            <AtlasLinkButton size='small' variant='ghost' to={`/agenda/events?workspace=${workspaceId}#event-prep`} className='agenda-start'>{text.goToAgenda}</AtlasLinkButton>
        </div>
    </Surface>;
};
