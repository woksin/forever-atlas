// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { QueryState } from '../../../Design/QueryState';
import { formatSignedCopper } from '../../../Farming/money';
import type { CharacterNames } from '../../../Farming/useCharacterNames';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { CashDirection } from '../../CashDirection';
import { gdkpText } from '../gdkpText';
import { GdkpCashForm } from '../Recording/GdkpCashForm';
import { RemoveGdkpCashButton } from '../Removing/RemoveGdkpCashButton';
import { GdkpInWorkspace } from './Listing';
import type { GdkpCashRow, GdkpRaidWeek } from './Listing';
import '../../Ledger.css';

export const formatRaidDate = (date: string | Date, locale?: string) =>
    new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' }).format(new Date(date));

const GdkpWeeks = ({ weeks }: { weeks: GdkpRaidWeek[] }) => {
    const text = useTranslation(gdkpText);
    const { locale } = useMessageFormat();
    const gold = (amount: number) => formatSignedCopper(amount, true, locale);
    return (
        <>
            <h3 className='ledger-subheading'>{text.weekly}</h3>
            <p className='ledger-body-small ledger-text--secondary'>{text.weekNote}</p>
            <NativeCardTable aria-label={text.weekly}>
                <thead><tr>{[text.week, text.received, text.paid, text.net].map(label => <th scope='col' key={label}>{label}</th>)}</tr></thead>
                <tbody>
                    {weeks.map(week => <tr key={week.weekStart ? `${week.region}:${week.weekStart}` : 'unplaced'}>
                        <td>{week.weekStart ? `${formatRaidDate(week.weekStart, locale)} · ${week.region}` : text.weekNotPlaced}</td>
                        <td className='ledger-table__gold'>{gold(week.receivedCopper)}</td>
                        <td className='ledger-table__gold'>{gold(-week.paidCopper)}</td>
                        <td className='ledger-table__gold'>{gold(week.netCopper)}</td>
                    </tr>)}
                </tbody>
            </NativeCardTable>
        </>
    );
};

const GdkpEntry = ({ workspaceId, characters, entry }: { workspaceId: string; characters: CharacterNames; entry: GdkpCashRow }) => {
    const text = useTranslation(gdkpText);
    const { locale } = useMessageFormat();
    const [editing, setEditing] = useState(false);
    const received = entry.direction === CashDirection.income;
    return (
        <>
            <tr>
                <td>{formatRaidDate(entry.raidDate, locale)}</td>
                <td>{entry.raid}</td>
                <td>{characters.nameOf(entry.characterId)}</td>
                <td>{received ? text.received : text.paid}</td>
                <td className='ledger-table__gold'>{formatSignedCopper(received ? entry.copper : -entry.copper, true, locale)}</td>
                <td>
                    <Button size='small' variant='ghost' disabled={editing} onClick={() => setEditing(true)}>{text.edit}</Button>
                    {!editing && <RemoveGdkpCashButton workspaceId={workspaceId} entry={entry} />}
                </td>
            </tr>
            {editing && <tr><td colSpan={6}>
                <GdkpCashForm workspaceId={workspaceId} characters={characters} entry={entry} close={() => setEditing(false)} />
            </td></tr>}
        </>
    );
};

export const GdkpLedgerPanel = ({ workspaceId, characters, characterId }: { workspaceId: string; characters: CharacterNames; characterId?: string }) => {
    const text = useTranslation(gdkpText);
    const [result] = GdkpInWorkspace.use({ workspaceId: Guid.parse(workspaceId), characterId: characterId ? Guid.parse(characterId) : undefined });
    return (
        <Surface as='section' className='ledger-panel ledger-panel--roomy' aria-labelledby='ledger-gdkp-title'>
            <h2 id='ledger-gdkp-title' className='ledger-heading'>{text.title}</h2>
            <p className='ledger-body-small ledger-text--secondary'>{text.intro}</p>
            <GdkpCashForm key={characterId ?? 'account'} workspaceId={workspaceId} characters={characters} initialCharacterId={characterId} />
            <QueryState {...result} hasData={result.hasData} isEmpty={result.hasData && !result.data?.rows?.length} emptyMessage={text.empty}>
                {!!result.data?.rows?.length && <>
                    <GdkpWeeks weeks={result.data.weeks} />
                    <NativeCardTable aria-label={text.entries}>
                        <thead><tr>{[text.date, text.raid, text.character, text.direction, text.amount, text.actions].map(label => <th scope='col' key={label}>{label}</th>)}</tr></thead>
                        <tbody>
                            {result.data.rows.map(entry => <GdkpEntry key={entry.id.toString()} workspaceId={workspaceId} characters={characters} entry={entry} />)}
                        </tbody>
                    </NativeCardTable>
                </>}
            </QueryState>
        </Surface>
    );
};
