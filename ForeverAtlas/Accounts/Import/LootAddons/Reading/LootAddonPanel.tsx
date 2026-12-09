// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef } from 'react';
import { Link as RouterLink, useLocation } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Surface } from '@cratis/components/Common';
import { QueryState } from '../../../../Design/QueryState';
import { ItemLabel, ItemNames, useItemNames } from '../../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../../../Localization/useMessageFormat';
import { lootAddonText } from '../lootAddonText';
import './LootAddonPanel.css';
import type { LootAddonEntry } from '../LootAddonEntry';
import { LootAddonHistoryForCharacter } from './Reading';

const adapterName = (source: string) => source === 'gargul' ? 'Gargul' : 'RCLootCouncil Classic';

export const LootHistoryLink = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const text = useTranslation(lootAddonText);
    return <RouterLink className='loot-addon__chip-link' to={`/characters/${characterId}?workspace=${workspaceId}#loot-received`}>{text.historyLink}</RouterLink>;
};

export const LootAddonPanel = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const text = useTranslation(lootAddonText);
    const names = useItemNames(workspaceId);
    const [result] = LootAddonHistoryForCharacter.use({ workspaceId, characterId });
    const entries = result.data.find(row => row.workspaceId.toString() === workspaceId.toString() && row.id.toString() === characterId.toString())?.entries ?? [];
    const reserves = entries.filter(entry => entry.isSoftReserve);
    const { hash } = useLocation();
    const panel = useRef<HTMLElement>(null);
    useEffect(() => { if (hash === '#loot-received') panel.current?.scrollIntoView(); }, [characterId, hash]);

    return <Surface as='section' id='loot-received' aria-labelledby='loot-received-title' className='loot-addon__panel' ref={panel}>
        <h2 id='loot-received-title' className='loot-addon__title'>{text.received}</h2>
        <p className='loot-addon__text loot-addon__text--muted'>{text.evidenceOnly}</p>
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
            isEmpty={entries.length === 0} emptyMessage={text.empty}>
            <LootEntries entries={entries.filter(entry => !entry.isSoftReserve)} names={names} />
            {reserves.length > 0 && <>
                <h3 className='loot-addon__subtitle'>{text.reserves}</h3>
                <LootEntries entries={reserves} names={names} />
            </>}
        </QueryState>
        <RouterLink to={`/settings?workspace=${workspaceId}#import-raid-loot`}>{text.title}</RouterLink>
    </Surface>;
};

const LootEntries = ({ entries, names }: { entries: LootAddonEntry[]; names: ItemNames }) => {
    const { locale } = useMessageFormat();
    const date = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
    if (!entries.length) return null;
    return <ul className='loot-addon__list'>
        {entries.map(entry => <li key={entry.recordId} className='loot-addon__entry'>
            <ItemLabel itemId={entry.itemId} names={names} />{' — '}
            {[entry.date && date.format(new Date(`${entry.date}T00:00:00Z`)), entry.instance, entry.response, adapterName(entry.source)].filter(Boolean).join(' · ')}
        </li>)}
    </ul>;
};
