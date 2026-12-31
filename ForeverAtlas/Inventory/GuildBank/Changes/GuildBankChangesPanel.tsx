// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { TextInput } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { useId, useState } from 'react';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { RowWindowFooter, useRowWindow } from '../../../Design/RowWindow';
import type { CharacterNames } from '../../../Farming/useCharacterNames';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ItemLabel, type ItemNames } from '../../ItemCatalog/Listing/ItemLabel';
import { GuildBankChangesInWorkspace, type GuildBankTabChanges } from './Changes';
import { guildBankChangesText } from './guildBankChangesText';

export const GuildBankChangesPanel = ({ workspaceId, names, characters }: { workspaceId: Guid; names: ItemNames; characters: CharacterNames }) => {
    const text = useTranslation(guildBankChangesText);
    const format = useMessageFormat();
    const filterId = useId();
    const [filter, setFilter] = useState('');
    const [result] = GuildBankChangesInWorkspace.use({ workspaceId });
    const search = filter.trim().toLocaleLowerCase(format.locale);
    const tabs = result.data;
    const matchesItem = (id: number) => id.toString() === search || names.get(id)?.name.toLocaleLowerCase(format.locale).includes(search);
    const visibleTabs = (search ? tabs.filter(tab => tab.readings.some(reading => reading.changes.some(change => matchesItem(change.itemId)))) : tabs)
        .map(tab => ({ tab, viewer: characters.nameOf(tab.characterId) }))
        .sort((left, right) => left.tab.guildName.localeCompare(right.tab.guildName, format.locale)
            || left.viewer.localeCompare(right.viewer, format.locale) || left.tab.tabIndex - right.tab.tabIndex);
    const rows = useRowWindow(visibleTabs, undefined, search);
    return <Panel title={text.title}>
        <p className='atlas-text-body atlas-text-secondary'>{text.notice}</p>
        <QueryState {...result} hasData={result.hasData} isEmpty={tabs.length === 0} emptyMessage={text.nextReading}>
            <div className='inventory-field'>
                <label className='inventory-field__label' htmlFor={filterId}>{text.filter}</label>
                <TextInput id={filterId} value={filter} onChange={setFilter} />
            </div>
            {visibleTabs.length === 0 && <p role='status' className='atlas-text-body atlas-text-secondary'>{text.noMatch}</p>}
            <div className='grid gap-[4px] [overflow-wrap:anywhere]'>
                {rows.shown.map(({ tab, viewer }) => <TabTimeline key={JSON.stringify([tab.characterId.toString(), tab.guildName, tab.tabIndex])}
                    tab={tab} viewer={viewer} names={names} itemMatches={id => !search || !!matchesItem(id)} filtered={!!search} startsOpen={tabs.length === 1} />)}
            </div>
            <RowWindowFooter rows={rows} />
        </QueryState>
    </Panel>;
};

const TabTimeline = ({ tab, viewer, names, itemMatches, filtered, startsOpen }: {
    tab: GuildBankTabChanges; viewer: string; names: ItemNames; itemMatches: (id: number) => boolean; filtered: boolean; startsOpen: boolean;
}) => {
    const text = useTranslation(guildBankChangesText);
    const format = useMessageFormat();
    const [open, setOpen] = useState(startsOpen);
    return <details open={open} onToggle={event => setOpen(event.currentTarget.open)}>
        <summary>{format.fill(text.tab, { guild: tab.guildName, index: tab.tabIndex, tab: tab.tabName, viewer })}</summary>
        {open && <ol className='grid gap-[8px]' role='list'>
            {tab.readings.map(reading => {
                const changes = reading.changes.filter(change => itemMatches(change.itemId));
                const at = format.instant(reading.at);
                if (!reading.comparedWith) return <li key={reading.at.toISOString()}>
                    {format.fill(text.firstReading, { at })}
                    {tab.readings.length === 1 && <p>{text.nextReading}</p>}
                </li>;
                if (filtered && changes.length === 0) return null;
                return <li key={reading.at.toISOString()}>
                    <span>{format.fill(text.interval, { from: format.instant(reading.comparedWith), at })}</span>
                    <p className='atlas-text-secondary'>{text.unknownBetween}</p>
                    {changes.length === 0 ? <p>{text.noNetChange}</p> : <ul role='list'>
                        {changes.map(({ itemId, delta }) => <li key={itemId}>
                            {names.has(itemId) ? <ItemLabel itemId={itemId} names={names} /> : format.fill(text.itemId, { id: itemId })}
                            {' · '}{delta > 0 ? '+' : ''}{format.number(delta)}
                        </li>)}
                    </ul>}
                </li>;
            })}
        </ol>}
    </details>;
};
