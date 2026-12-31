// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { dateInZone } from '../../Agenda/Week/weekItems';
import { FoldedPanel } from '../../Design/Planning';
import { QueryState } from '../../Design/QueryState';
import { formatSignedCopper } from '../../Farming/money';
import { fillTemplate } from '../../Localization/fillTemplate';
import { GainsBetweenDates } from './Gains';
import type { CharacterGains } from './Gains';
import type { ObservedChange } from './GainsComparison';
import { ObservedCollectionKind } from './ObservedCollectionKind';
import { gainsText } from './gainsText';
import '../Scorecard/ScorecardPanel.css';

const DAY_MS = 24 * 60 * 60 * 1000;
const isDate = (value: string) => /^\d{4}-\d{2}-\d{2}$/.test(value);

const signed = (value: number, locale: string) => `${value < 0 ? '−' : value > 0 ? '+' : ''}${Math.abs(value).toLocaleString(locale)}`;

/** Observed changes of each character between two dates. Every figure and its observation time come from the server. */
export const GainsPanel = ({ workspaceId, timeZone, now }: { workspaceId: Guid; timeZone: string; now: Date }) => {
    const text = useTranslation(gainsText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const fieldId = useId();
    const [from, setFrom] = useState(() => dateInZone(new Date(now.getTime() - 7 * DAY_MS), timeZone));
    const [to, setTo] = useState(() => dateInZone(now, timeZone));
    const valid = isDate(from) && isDate(to) && from < to;
    const [result] = GainsBetweenDates.use({ workspaceId, fromDate: valid ? from : '', toDate: valid ? to : '', timeZoneId: timeZone });
    const characters = valid ? result.data ?? [] : [];
    const formatCopper = (value: number) => formatSignedCopper(value, false, locale);

    const figure = (point: number | undefined | null, at: Date | undefined | null, format: (value: number) => string) =>
        at === undefined || at === null || point === undefined || point === null ? text.notObserved : format(point);
    const change = (value: ObservedChange, format: (change: number) => string) =>
        value.fromAt && value.toAt ? (value.change === undefined || value.change === null ? text.noChange : format(value.change)) : text.notObserved;

    const table = (character: CharacterGains) => {
        const row = (label: string, value: ObservedChange, format: (value: number) => string) => (
            <tr key={label}>
                <th scope='row'>{label}</th>
                <td>{figure(value.from, value.fromAt, format)}</td>
                <td>{figure(value.to, value.toAt, format)}</td>
                <td>{change(value, change => (format === formatCopper ? formatSignedCopper(change, true, locale) : signed(change, locale)))}</td>
            </tr>
        );
        const section = (label: string, rows: { label: string; value: ObservedChange }[]) => rows.length === 0
            ? <tr><th scope='row'>{label}</th><td colSpan={3}>{text.notObserved}</td></tr>
            : rows.map(entry => row(entry.label, entry.value, value => value.toLocaleString(locale)));
        const collectionLabels: Record<ObservedCollectionKind, string> = {
            [ObservedCollectionKind.mounts]: text.mounts,
            [ObservedCollectionKind.companions]: text.companions,
            [ObservedCollectionKind.titles]: text.titles,
            [ObservedCollectionKind.toys]: text.toys,
        };
        const reputation = character.reputation;
        return (
            <div className='scorecard-scroll' key={character.id.toString()}>
                <h3 className='scorecard-heading'>{character.name}</h3>
                <table className='scorecard-table' aria-label={fillTemplate(text.tableLabel, { name: character.name })}>
                    <thead><tr>
                        <th scope='col'>{text.section}</th>
                        <th scope='col'>{fillTemplate(text.onDate, { date: from })}</th>
                        <th scope='col'>{fillTemplate(text.onDate, { date: to })}</th>
                        <th scope='col'>{text.change}</th>
                    </tr></thead>
                    <tbody>
                        {row(text.level, character.level, value => String(value))}
                        {row(text.gold, character.gold, formatCopper)}
                        {!reputation.fromAt || !reputation.toAt
                            ? <tr><th scope='row'>{text.reputation}</th><td colSpan={3}>{text.notObserved}</td></tr>
                            : reputation.factions.length === 0
                                ? <tr><th scope='row'>{text.reputation}</th><td colSpan={3}>{text.reputationNone}</td></tr>
                                : reputation.factions.map(faction => (
                                    <tr key={faction.factionId}>
                                        <th scope='row'>{text.reputation}: {fillTemplate(text.faction, { id: faction.factionId })}</th>
                                        <td colSpan={2} />
                                        <td>{faction.fromValue === undefined && faction.fromStanding === undefined || faction.toStanding === undefined && faction.toValue === undefined
                                            ? text.notObserved
                                            : faction.change === undefined || faction.change === null ? text.noChange : signed(faction.change, locale)}</td>
                                    </tr>))}
                        {section(text.professions, character.professions.map(profession => ({
                            label: fillTemplate(text.professionSkill, { name: profession.name }), value: profession.skill,
                        })))}
                        {section(text.collections, character.collections.map(collection => ({
                            label: collectionLabels[collection.kind], value: collection.count,
                        })))}
                    </tbody>
                </table>
            </div>
        );
    };

    return (
        <FoldedPanel title={text.title}>
            <p className='scorecard-text scorecard-muted'>{text.intro}</p>
            <div className='scorecard-scroll'>
                <label htmlFor={`${fieldId}-from`}>{text.from} </label>
                <input id={`${fieldId}-from`} type='date' value={from} max={to || undefined} onChange={event => setFrom(event.target.value)} aria-invalid={!valid || undefined} />
                {' '}
                <label htmlFor={`${fieldId}-to`}>{text.to} </label>
                <input id={`${fieldId}-to`} type='date' value={to} min={from || undefined} onChange={event => setTo(event.target.value)} aria-invalid={!valid || undefined} />
            </div>
            {!valid
                ? <p role='alert' className='scorecard-text'>{text.invalid}</p>
                : <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized}
                    isSuccess={result.isSuccess} isEmpty={characters.length === 0} emptyMessage={text.empty}>
                    {characters.map(table)}
                </QueryState>}
            <p className='scorecard-text scorecard-muted'>{text.note}</p>
        </FoldedPanel>
    );
};
