// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import type { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { SettingsSectionLink } from '../Search/SettingsSectionLink';
import type { SettingChange, SettingChangeGroup } from './settingChanges';
import { settingsChangesText } from './settingsChangesText';
import { useBrowserSettingChanges } from './useBrowserSettingChanges';
import { useNotificationChanges } from './useNotificationChanges';
import { useRetentionChanges } from './useRetentionChanges';
import { SettingsChangesViewModel } from './SettingsChangesViewModel';
import { useWorkspaceChanges } from './useWorkspaceChanges';
import './SettingsChanges.css';

interface ChangeRowProps {
    row: SettingChange;
    scope: SettingChangeGroup['scope'];
    busy: boolean;
    onReset: () => void;
}

const ChangeRow = ({ row, scope, busy, onReset }: ChangeRowProps) => {
    const text = useTranslation(settingsChangesText);
    const { fill } = useMessageFormat();
    return (
        <li className='settings-changes__row'>
            <div>
                <SettingsSectionLink path={row.path}>{row.name}</SettingsSectionLink>
                <p className='settings-changes__secondary'>{text.scope[scope]}</p>
            </div>
            <Button size='small' variant='outline' disabled={busy} className='settings-changes__reset'
                aria-label={fill(text.resetName, { name: row.name })} onClick={onReset} label={text.reset} />
        </li>
    );
};

const useChangeGroups = (workspaceId?: Guid, isDemo?: boolean): SettingChangeGroup[] => {
    const browser = useBrowserSettingChanges();
    const workspace = useWorkspaceChanges(workspaceId);
    const notifications = useNotificationChanges(isDemo ? undefined : workspaceId);
    const retention = useRetentionChanges();
    return [browser, ...workspace, ...notifications, retention];
};

const ChangesForSelection = withViewModel<SettingsChangesViewModel, { workspaceId?: Guid; isDemo?: boolean }>(SettingsChangesViewModel, ({ viewModel: changes, props: { workspaceId, isDemo } }) => {
    const groups = useChangeGroups(workspaceId, isDemo);
    const { reset, busy } = changes;
    const confirmed = changes.isConfirmed(groups);
    useEffect(() => changes.observe(confirmed), [changes, reset, confirmed]);
    const text = useTranslation(settingsChangesText);
    const { fill } = useMessageFormat();
    const headingId = useId();
    const loading = groups.some(group => group.status === 'loading');
    const unavailable = groups.some(group => group.status === 'unavailable');
    const rows = groups.flatMap(group => group.rows.map(row => (
        <ChangeRow key={`${group.id}:${row.id}`} row={row} scope={group.scope} busy={busy} onReset={() => void changes.restore(group.id, row)} />
    )));

    return (
        <section aria-labelledby={headingId} className='settings-changes'>
            <h2 id={headingId} className='settings-changes__title'>{text.title}</h2>
            {unavailable && <div role='alert'><Message severity='warn' text={text.unavailable} live={false} /></div>}
            {loading && <p role='status' className='settings-changes__secondary settings-changes__text'>{text.loading}</p>}
            {rows.length > 0
                ? <ul className='settings-changes__list'>{rows}</ul>
                : !loading && !unavailable && <p className='settings-changes__secondary settings-changes__text'>{text.empty}</p>}
            <div role='status'>
                {reset && busy && fill(text.resetting, { name: reset.name })}
                {reset?.phase === 'done' && fill(text.resetDone, { name: reset.name })}
            </div>
            {reset?.phase === 'failed' && <Message severity='error' text={fill(text.resetFailed, { name: reset.name })} />}
        </section>
    );
});

export const SettingsChanges = () => {
    const { selected } = useSelectedWorkspace();
    return <ChangesForSelection key={selected?.id.toString()} workspaceId={selected?.id} isDemo={selected?.isDemo} />;
};
