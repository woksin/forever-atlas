// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext, useId, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Guid } from '@cratis/fundamentals';
import type { QueryResultWithState } from '@cratis/arc/queries';
import { useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import { Message, ProgressSpinner } from '@cratis/components/Display';
import { Dropdown } from '@cratis/components/Dropdown';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { notificationsText } from '../notificationsText';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { useAccessibility } from '../../Design/AccessibilityContext';
import { designText } from '../../Design/designText';
import { QueryFailure } from '../../Design/QueryState';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { BrowserNotificationContext } from '../BrowserNotificationContext';
import { AlertDeliverySections } from '../AlertDelivery/AlertDeliverySections';
import { NotificationCategory } from '../NotificationCategory';
import { AcknowledgeAlertButton } from './Acknowledging/AcknowledgeAlertButton';
import { AlertsInWorkspace, type FiredAlert } from './Listing/Listing';
import './AlertHistoryPage.css';

const HistoryFilter = ({ label, value, options, onChange }: {
    label: string;
    value: string;
    options: { label: string; value: string }[];
    onChange: (value: string) => void;
}) => {
    const id = useId();
    return (
        <div className='alert-history-filter'>
            <label id={`${id}-label`} htmlFor={id}>{label}</label>
            <Dropdown<string> id={id} aria-labelledby={`${id}-label`} options={options} value={value} onChange={onChange}
                pt={{ popover: { style: { fontSize: 'var(--cratis-font-size-md)' } } }} />
        </div>
    );
};

const HistoryFeed = ({ workspaceId, alerts, names }: {
    workspaceId: Guid;
    alerts: FiredAlert[];
    names: ReadonlyMap<string, string>;
}) => {
    const { history: text, categories } = useTranslation(notificationsText);
    const format = useMessageFormat();
    const { preferences } = useAccessibility();
    const dateTime = new Intl.DateTimeFormat(format.locale, {
        dateStyle: 'medium', timeStyle: 'short',
        hour12: preferences.timeFormat === 'system' ? undefined : preferences.timeFormat === 'hour12',
    });

    return (
        <ul className='alert-history-feed' role='list' aria-label={text.title}>
            {alerts.map(alert => (
                <li key={alert.id.toString()}>
                    <Surface className='alert-history-entry'>
                        <h2>{alert.title}</h2>
                        <p>{alert.detail}</p>
                        <p className='alert-history-metadata alert-history-secondary'>
                            {dateTime.format(new Date(alert.firedAt))} · {categories[alert.kind] ?? alert.kind} · {alert.characterId
                                ? names.get(alert.characterId.toString()) ?? text.unknownCharacter
                                : text.workspace}
                        </p>
                        {alert.acknowledgedAt
                            ? <p className='alert-history-secondary'>{format.fill(text.acknowledgedAt, { time: dateTime.format(new Date(alert.acknowledgedAt)) })}</p>
                            : <AcknowledgeAlertButton workspaceId={workspaceId} alertId={alert.id} title={alert.title} />}
                    </Surface>
                </li>
            ))}
        </ul>
    );
};

const HistoryResults = ({ workspaceId, result, names }: {
    workspaceId: Guid;
    result: QueryResultWithState<FiredAlert[]>;
    names: ReadonlyMap<string, string>;
}) => {
    const { history: text } = useTranslation(notificationsText);
    const { query } = useTranslation(designText);
    if (!result.isAuthorized) return <div role='alert'><Message severity='warn' text={query.unauthorized} live={false} /></div>;
    if (!result.isSuccess && !result.isPerforming) return <QueryFailure />;
    if (result.isPerforming && !result.hasData) return <ProgressSpinner className='alert-history-progress' aria-label={query.loading} />;
    if (!result.data?.length) return <p className='alert-history-secondary' role='status'>{text.empty}</p>;
    return <HistoryFeed workspaceId={workspaceId} alerts={result.data} names={names} />;
};

const useHistoryKind = () => {
    const [params, setParams] = useSearchParams();
    const requestedKind = params.get('kind');
    const kind = Object.values(NotificationCategory).find(category => category === requestedKind) ?? '';
    const setKind = (value: string) => setParams(previous => {
        const next = new URLSearchParams(previous);
        if (value) next.set('kind', value);
        else next.delete('kind');
        return next;
    }, { replace: true });
    return [kind, setKind] as const;
};

const History = ({ workspaceId }: { workspaceId: Guid }) => {
    const { history: text, categories } = useTranslation(notificationsText);
    const [kind, setKind] = useHistoryKind();
    const [character, setCharacter] = useState('');
    const [status, setStatus] = useState('');
    const [result] = AlertsInWorkspace.use({
        workspaceId,
        kind: kind || undefined,
        characterId: character ? Guid.parse(character) : undefined,
        acknowledged: status ? status === 'acknowledged' : undefined,
    });
    const [directory] = CharactersInWorkspace.use({ workspaceId });
    const characters = directory.isReady && directory.isSuccess && directory.isAuthorized ? directory.data : [];
    const names = new Map(characters.map(entry => [entry.id.toString(), entry.name]));
    const notifications = useContext(BrowserNotificationContext);

    return (
        <div className='alert-history-stack'>
            {notifications?.historyWriteFailed && (
                <div role='alert'><Message severity='warn' text={text.writeFailed} live={false} /></div>
            )}
            <div className='alert-history-filters'>
                <HistoryFilter label={text.kind} value={kind} onChange={setKind} options={[
                    { label: text.allKinds, value: '' },
                    ...Object.values(NotificationCategory).map(category => ({ label: categories[category] ?? category, value: category })),
                ]} />
                <HistoryFilter label={text.character} value={character} onChange={setCharacter} options={[
                    { label: text.allCharacters, value: '' },
                    ...characters.map(entry => ({ label: entry.name, value: entry.id.toString() })),
                ]} />
                <HistoryFilter label={text.status} value={status} onChange={setStatus} options={[
                    { label: text.anyStatus, value: '' },
                    { label: text.unacknowledged, value: 'new' },
                    { label: text.acknowledged, value: 'acknowledged' },
                ]} />
            </div>
            <HistoryResults workspaceId={workspaceId} result={result} names={names} />
        </div>
    );
};

export const AlertHistoryPage = () => {
    const { history: text } = useTranslation(notificationsText);
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    return (
        <div className='alert-history-stack'>
            <h1 className='alert-history-heading'>{text.title}</h1>
            <p className='alert-history-secondary'>{text.intro}</p>
            {isFailed ? <Message severity='error' text={text.workspacesFailed} /> : selected
                ? <>
                    {!selected.isDemo && <AlertDeliverySections key={`delivery:${selected.id}`} workspaceId={selected.id} />}
                    <History key={selected.id.toString()} workspaceId={selected.id} />
                </>
                : <p role='status'>{isLoading ? text.loadingWorkspaces : text.chooseWorkspace}</p>}
        </div>
    );
};
