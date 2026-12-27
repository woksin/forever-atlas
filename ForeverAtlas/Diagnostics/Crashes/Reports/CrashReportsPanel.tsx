// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useMemo } from 'react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, Surface, Switch } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { saveDiagnosticsFile } from '../../diagnosticsApi';
import { diagnosticsText } from '../../diagnosticsText';
import { CrashReportsViewModel } from './CrashReportsViewModel';
import { ClearCrashReports, DeleteCrashReport, Local as ReadCrashReports, SetCrashReporting } from './Reports';
import './CrashReportsPanel.css';
import '../../../Agenda/agenda.css';

type Props = { attachments: string[]; changeAttachments: (ids: string[]) => void };

export const CrashReportsPanel = withViewModel<CrashReportsViewModel, Props>(CrashReportsViewModel, ({ viewModel, props: { attachments, changeAttachments } }) => {
    const { crashes: text } = useTranslation(diagnosticsText);
    const { instant } = useMessageFormat();
    const [confirm] = useConfirmationDialog();
    const query = useMemo(() => new ReadCrashReports(), []);
    const [preference] = SetCrashReporting.use();
    const [deleteCommand] = DeleteCrashReport.use();
    const [clear] = ClearCrashReports.use();
    const { state, viewId, busy, failed, unreadable, copied, report } = viewModel;

    const reportId = report?.id.toString();
    const attached = reportId !== undefined && attachments.includes(reportId);

    useEffect(() => viewModel.start(query), [viewModel, query]);

    const refresh = () => viewModel.refresh(query, attachments, changeAttachments);

    const remove = async (id?: string) => {
        const answer = await confirm(id ? text.delete : text.clear, id ? text.confirmDelete : text.confirmClear, DialogButtons.YesNo);
        if (answer === DialogResult.Yes) await viewModel.remove(id, query, { delete: deleteCommand, clear }, attachments, changeAttachments);
    };

    return <Surface as='section' className='crash-reports agenda-panel'>
        <h2 className='crash-reports__title'>{text.title}</h2>
        <p className='crash-reports__description'>{text.description}</p>
        <div><Switch label={text.optIn} checked={state?.enabled ?? false}
            disabled={busy || state === undefined} onChange={enabled => { void viewModel.setEnabled(enabled, preference); }} /></div>
        <div className='crash-reports__actions'>
            <Button variant='ghost' label={text.refresh} disabled={busy} onClick={() => { void refresh(); }} />
            <Button variant='ghost' tone='critical' label={text.clear} disabled={busy || (!unreadable && !state?.reports.length)} onClick={() => { void remove(); }} />
        </div>
        {state?.reports.length === 0 && <p className='crash-reports__empty'>{text.empty}</p>}
        {!!state?.reports.length && <ul className='crash-reports__list' aria-label={text.title}>
            {state.reports.map(item => {
                const id = item.id.toString();
                return <li key={id}>
                    <Button variant={viewId === id ? 'outline' : 'ghost'} disabled={busy} aria-pressed={viewId === id}
                        onClick={() => viewModel.view(id)}
                        label={`${instant(item.capturedAt)} — ${text.sources[item.source as keyof typeof text.sources]}${attachments.includes(id) ? ` — ${text.attached}` : ''}`} />
                </li>;
            })}
        </ul>}
        {report && reportId !== undefined && <>
            <pre className='crash-reports__preview' role='region' aria-label={text.preview} tabIndex={0}>{report.text}</pre>
            <div className='crash-reports__actions'>
                <Button variant='ghost' label={text.copy} disabled={busy} onClick={() => { void viewModel.copy(report.text); }} />
                <Button variant='ghost' label={text.save} disabled={busy} onClick={() => saveDiagnosticsFile(report.text, 'forever-atlas-crash-report.json')} />
                <Button variant='ghost' label={attached ? text.detach : text.attach} disabled={busy}
                    onClick={() => changeAttachments(attached ? attachments.filter(id => id !== reportId) : [...attachments, reportId])} />
                <Button variant='ghost' tone='critical' label={text.delete} disabled={busy} onClick={() => { void remove(reportId); }} />
            </div>
        </>}
        {copied && <Message severity='success'>{text.copied}</Message>}
        {unreadable && <div role='alert'><Message severity='warn' text={text.unreadable} live={false} /></div>}
        {failed && !unreadable && <div role='alert'><Message severity='warn' text={text.unavailable} live={false} /></div>}
    </Surface>;
});
