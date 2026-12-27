// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, DatePickerInput, Surface } from '@cratis/components/Common';
import { DateOnly, Guid } from '@cratis/fundamentals';
import { usePlannedRunDate } from '../../Agenda/RunRoster/usePlannedRunDate';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { QueryState } from '../../Design/QueryState';
import { useRefreshOn } from '../../Design/useRefreshOn';
import { useGoalItems } from '../../Goals/Tree/useGoalItems';
import { useAccountRevision } from '../../Inventory/Holdings/useAccountRevision';
import { useItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { PrivatePageQueryState, usePrivatePageAnswer } from '../../Workspaces/PrivatePages/usePrivatePageAnswer';
import { usePrivatePagesChangeToken } from '../../Workspaces/PrivatePages/usePrivatePagesChangeToken';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { ForSupplyDrives } from './Listing/Listing';
import { StartSupplyDrive } from './Starting/Starting';
import { SupplyDriveCard } from './SupplyDriveCard';
import { supplyDriveText } from './supplyDriveText';
import { maxNameLength } from './supplyInput';
import { useSubmissionId } from './useSubmissionId';
import { useSupplyCommand } from './useSupplyCommand';
import '../../Agenda/agenda.css';
import '../groups.css';

const newDriveHeading = 'new-supply-drive-title';

const NewDriveForm = ({ workspaceId, refresh }: { workspaceId: Guid; refresh: () => Promise<unknown> }) => {
    const text = useTranslation(supplyDriveText);
    const [name, setName] = useState('');
    const planned = usePlannedRunDate(newDriveHeading);
    const [date, setDate] = useState<Date | null>(() => planned ? DateOnly.parse(planned).toDate() : new Date());
    const dateLabel = useId();
    const driveId = useSubmissionId();
    const [start, setStart] = StartSupplyDrive.use();
    const { busy, error, run } = useSupplyCommand(refresh);
    const submit = async () => {
        if (!date) return;
        setStart({ workspaceId, driveId: driveId.id, name: name.trim(), date: DateOnly.fromDate(date).toString() });
        if (await run(() => start.execute(), driveId)) setName('');
    };
    return <Surface className='agenda-panel supply-drive'>
        <h2 id={newDriveHeading} className='agenda-heading'>{text.newDrive}</h2>
        <fieldset className='groups-fieldset agenda-stack' disabled={busy}>
            <div className='groups-actions supply-drive__start'>
                <LabeledTextInput label={text.name} help={text.nameHint} maxLength={maxNameLength} value={name}
                    onChange={value => { setName(value); driveId.edited(); }} />
                <div className='labeled-field'>
                    <label id={dateLabel}>{text.date}</label>
                    <DatePickerInput aria-labelledby={dateLabel} value={date} disabled={busy}
                        onChange={value => { setDate(value); driveId.edited(); }} />
                </div>
            </div>
            <div><Button variant='solid' disabled={busy || !name.trim() || !date} onClick={() => void submit()}>{text.start}</Button></div>
            {error && <p role='alert'>{error}</p>}
        </fieldset>
    </Surface>;
};

const SupplyDrivesWorkspace = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(supplyDriveText);
    const format = useMessageFormat();
    const request = { workspaceId };
    const [current, refresh] = ForSupplyDrives.use(request);
    const { answer: result, rereadFailed } = usePrivatePageAnswer(current, String(workspaceId));
    const reread = () => refresh(request);
    useRefreshOn(usePrivatePagesChangeToken(workspaceId), () => { void reread(); }, true);
    // Own stock follows the imported characters.
    useRefreshOn(useAccountRevision(workspaceId).revision, () => { void reread(); });
    const itemNames = useItemNames(workspaceId);
    const catalog = useGoalItems(workspaceId);
    const page = result.isReady && result.hasData ? result.data : undefined;
    const open = page?.drives.filter(drive => !drive.closed) ?? [];
    const closed = page?.drives.filter(drive => drive.closed) ?? [];
    const card = (drive: (typeof open)[number]) => <SupplyDriveCard key={drive.id.toString()} workspaceId={workspaceId} drive={drive}
        members={page?.members ?? []} itemNames={itemNames} catalog={catalog} refresh={reread} />;
    return <PrivatePageQueryState {...result} rereadFailed={rereadFailed} retry={reread} hasData={result.hasData} isEmpty={!page}
        emptyMessage={text.workspace}>{page && <>
            {open.length === 0 && <p className='agenda-text'>{text.empty}</p>}
            {open.map(card)}
            <NewDriveForm workspaceId={workspaceId} refresh={reread} />
            {closed.length > 0 && <details className='agenda-details supply-drive'>
                <summary>{format.fill(text.closedDrives, { count: closed.length })}</summary>
                <div className='agenda-stack'>{closed.map(card)}</div>
            </details>}
        </>}</PrivatePageQueryState>;
};

export const SupplyDrivesScreen = () => {
    const text = useTranslation(supplyDriveText);
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    return <div className='agenda-stack agenda-stack--loose'>
        <h1 className='agenda-title'>{text.title}</h1>
        {selected && !selected.isDemo ? <SupplyDrivesWorkspace key={selected.id.toString()} workspaceId={Guid.parse(selected.id.toString())} /> :
            <QueryState isReady isPerforming={isLoading} hasData={false} isAuthorized isSuccess={!isFailed} isEmpty emptyMessage={text.workspace}>{null}</QueryState>}
    </div>;
};
