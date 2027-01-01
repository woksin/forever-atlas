// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { LocalStorageOverview, type StorageOverview } from './Overview';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { BeforeUpdateBackupCard } from '../BackupCard/BeforeUpdateBackupCard';
import { LocalBackupsCard } from '../Backups/LocalBackupsCard';
import { RetentionPanel } from '../Pruning/RetentionPanel';
import { storageText } from './storageText';
import { FoldedPanel } from '../../../Design/Planning';
import { useScrollToAnchor } from '../../../Design/useScrollToAnchor';
import './StoragePage.css';

const StoreSizes = ({ stores, number }: { stores: StorageOverview['stores']; number: Intl.NumberFormat }) => {
    const text = useTranslation(storageText);
    return (
        <FoldedPanel title={text.sqlite}>
            <p className='storage-page__note'>{text.sqliteNote}</p>
            {stores.length === 0 ? <p role='status' className='storage-page__status'>{text.storesUnavailable}</p> :
                <NativeCardTable density='compact' aria-label={text.sqlite}>
                    <thead><tr>
                        <th scope='col'>{text.store}</th>
                        <th scope='col'>{text.kind}</th>
                        <th scope='col' className='storage-page__number'>{text.size}</th>
                    </tr></thead>
                    <tbody>{stores.map(store => (
                        <tr key={`${store.isReadModel}:${store.name}`}>
                            <th scope='row'>{store.name}</th>
                            <td>{store.isAnalytical ? text.analytical : store.isReadModel ? text.readModels : text.chronicle}</td>
                            <td className='storage-page__number'>{store.bytes == null ? text.sizeUnavailable : number.format(store.bytes)}</td>
                        </tr>
                    ))}</tbody>
                </NativeCardTable>}
        </FoldedPanel>
    );
};

const EventCounts = ({ overview, number }: { overview: StorageOverview; number: Intl.NumberFormat }) => {
    const text = useTranslation(storageText);
    return (
        <FoldedPanel title={text.events}>
            <p className='storage-page__note'>{text.eventsNote}</p>
            {!overview.eventCountsAvailable ? <p role='status' className='storage-page__status'>{text.eventsUnavailable}</p> :
                overview.eventCounts.length === 0 ? <p role='status' className='storage-page__status'>{text.noEvents}</p> :
                    <NativeCardTable density='compact' aria-label={text.events}>
                        <thead><tr>
                            <th scope='col'>{text.eventType}</th>
                            <th scope='col'>{text.source}</th>
                            <th scope='col' className='storage-page__number'>{text.count}</th>
                        </tr></thead>
                        <tbody>{overview.eventCounts.map(row => (
                            <tr key={`${row.category ?? ''}:${row.source ?? ''}`}>
                                <th scope='row'>{row.category ?? text.unknownType}</th>
                                <td>{row.source ?? text.unnamed}</td>
                                <td className='storage-page__number'>{number.format(row.count)}</td>
                            </tr>
                        ))}</tbody>
                    </NativeCardTable>}
        </FoldedPanel>
    );
};

export const StoragePage = () => {
    const text = useTranslation(storageText);
    const { locale } = useMessageFormat();
    const number = new Intl.NumberFormat(locale);
    const [result] = LocalStorageOverview.use();
    const overview = result.data;
    const { selected, workspaces, select } = useSelectedWorkspace();
    const workspaceId = selected?.id.toString();
    const [backupChoice, setBackupChoice] = useState<boolean>();
    useScrollToAnchor();

    return (
        <div className='storage-page'>
            <div className='storage-page__group atlas-no-print'>
                <div>
                    <h1 className='storage-page__title'>{text.title}</h1>
                    <p className='storage-page__intro'>{text.intro}</p>
                </div>
                <QueryState {...result} hasData={result.hasData} isEmpty={!overview} emptyMessage={text.unavailable}>
                    {overview && <>
                        <StoreSizes stores={overview.stores} number={number} />
                        <EventCounts overview={overview} number={number} />
                    </>}
                </QueryState>
                <section>
                    <h2 className='storage-page__heading'>{text.connector}</h2>
                    <p className='storage-page__note'>{text.connectorUnavailable}</p>
                </section>
                <section aria-labelledby='retention-heading'>
                    <h2 id='retention-heading' className='storage-page__heading'>{text.retention}</h2>
                    <RetentionPanel />
                    <p className='storage-page__deletion'>{text.deletion}</p>
                </section>
            </div>
            <LocalBackupsCard names={new Map(workspaces.map(workspace => [workspace.id.toString(), workspace.name]))} onRestored={select} />
            <BeforeUpdateBackupCard key={workspaceId} workspaceId={workspaceId} choice={backupChoice} onChoose={setBackupChoice} />
        </div>
    );
};
