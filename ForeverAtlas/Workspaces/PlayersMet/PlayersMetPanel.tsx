// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { DialogButtons } from '@cratis/arc.react/dialogs';
import { Button, Surface } from '@cratis/components/Common';
import { Dialog, DialogInitialFocus } from '@cratis/components/Dialogs';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { DisablePlayersMet } from './Disabling/Disabling';
import { EnablePlayersMet } from './Enabling/Enabling';
import { ForgetPlayersMet } from './Forgetting/Forgetting';
import { PlayersMetPanelViewModel, pageSize } from './PlayersMetPanelViewModel';
import { ForWorkspace } from './PlayersMetPage';
import type { PlayersMetPage } from './PlayersMetPage';
import { playersMetText } from './playersMetText';
import './PlayersMetPanel.css';

interface Props { workspaceId?: string }

export const PlayersMetPanel = withViewModel<PlayersMetPanelViewModel, Props>(PlayersMetPanelViewModel, ({ viewModel: panel, props: { workspaceId } }) => {
    const text = useTranslation(playersMetText);
    const format = useMessageFormat();
    const [history, setHistory] = useState<PlayersMetPage>();
    const [enable] = EnablePlayersMet.use();
    const [disable] = DisablePlayersMet.use();
    const [forget] = ForgetPlayersMet.use();
    const { page, refresh, pending, busy, failed } = panel;
    const unavailable = panel.unavailable || !workspaceId;
    const change = async (action: Parameters<typeof panel.change>[0]) => {
        await panel.change(action, workspaceId ? Guid.parse(workspaceId) : undefined, { enable, disable, forget });
        setHistory(undefined);
    };
    useEffect(() => {
        if (!workspaceId) return;
        const query = new ForWorkspace();
        let current = true;
        setHistory(undefined);
        void (async () => {
            try {
                const result = await query.perform({ workspaceId: Guid.parse(workspaceId), pageIndex: page });
                if (!current) return;
                if (!result.isAuthorized || result.errorCode === 'players-met.inactive-workspace') {
                    panel.queryUnavailable();
                } else if (result.isSuccess && result.hasData) {
                    setHistory(result.data);
                } else {
                    panel.queryFailed();
                }
            } catch {
                if (current) panel.queryFailed();
            }
        })();
        return () => {
            current = false;
            query.abortController?.abort();
        };
    }, [workspaceId, page, refresh, panel]);

    const time = (seconds: number) => new Date(seconds * 1000).toLocaleString(format.locale);
    return <>
        <p className='players-met__muted'>{text.notice}</p>
        {unavailable ? <p className='players-met__muted'>{text.unavailable}</p> : <>
            {failed && <Message severity='error' text={text.error} />}
            {!history && !failed && <p role='status'>{text.loading}</p>}
            {history && !history.enabled && <div><Button variant='outline' disabled={busy} onClick={() => void change('enable')}>{text.enable}</Button></div>}
            {history?.enabled && <>
                <p className='players-met__muted'>{text.addon}</p>
                <div className='players-met__row'>
                    <Button variant='outline' tone='critical' disabled={busy} onClick={() => panel.ask({ kind: 'disable' })}>{text.disable}</Button>
                    <Button variant='ghost' disabled={busy} onClick={() => panel.ask({ kind: 'all' })}>{text.forgetAll}</Button>
                </div>
                {history.rows.length === 0 && <p>{text.empty}</p>}
                {history.rows.slice(0, pageSize).map(({ id, encounter: row }) => <Surface key={id} className='players-met__card'>
                    <strong>{row.name}-{row.realm}</strong>
                    <span className='players-met__muted'>
                        {[row.class, row.level == null ? undefined : format.fill(text.level, { level: row.level }), row.place,
                            format.fill(text.joined, { time: time(row.joinedAt) }), row.leftAt == null ? undefined : format.fill(text.left, { time: time(row.leftAt) })]
                            .filter(Boolean).join(' · ')}
                    </span>
                    <div><Button variant='ghost' disabled={busy} onClick={() => panel.ask({ kind: 'person', id })}>{text.forgetPerson}</Button></div>
                </Surface>)}
                {(page > 0 || history.rows.length > pageSize) && <div className='players-met__row'>
                    <Button variant='ghost' disabled={busy || page === 0} onClick={() => panel.previous()}>{text.previous}</Button>
                    <Button variant='ghost' disabled={busy || history.rows.length <= pageSize} onClick={() => panel.next()}>{text.next}</Button>
                </div>}
            </>}
            <Dialog title={pending?.kind === 'disable' ? text.confirmDisable : pending?.kind === 'person' ? text.confirmPerson : text.confirmAll}
                visible={pending !== undefined} buttons={DialogButtons.OkCancel} okLabel={text.confirm} cancelLabel={text.cancel}
                initialFocus={DialogInitialFocus.Cancel} isBusy={busy} dismissable={!busy}
                pt={{ confirm: { className: 'players-met__confirm' } }}
                onClose={() => { if (!busy) panel.dismiss(); }}
                onCancel={() => { panel.dismiss(); return !busy; }}
                onConfirm={async () => { if (pending) await change(pending); return true; }} children={null} />
        </>}
    </>;
});
