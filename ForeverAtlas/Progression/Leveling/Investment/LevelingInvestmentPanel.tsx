// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Dropdown } from '@cratis/components/Dropdown';
import { Tag } from '@cratis/components/Display';
import { formatCopper, formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { FoldedPanel } from '../../../Design/Planning';
import { TrainingBudgetLine } from '../../Training/Assistant/TrainingAssistantPanel';
import { LevelingInvestmentForCharacter, type InvestmentOption } from './Investment';
import { investmentText } from './investmentText';

const dictionaryLabel = (dictionary: Record<string, string>, key: string, fallback: string) => dictionary[key] ?? fallback;

const walletCoverage = (covered: boolean | null | undefined, text: ReturnType<typeof investmentText.forLocale>) =>
    covered == null ? text.unknown : covered ? text.covered : text.short;

const InvestmentRow = ({ row }: { row: InvestmentOption }) => {
    const text = useTranslation(investmentText);
    const { fill, locale, number } = useMessageFormat();
    const owned = row.evidence === 'ownedGear';
    return <tr>
        <th scope='row'>
            {row.name ?? (row.itemId == null ? text.unknown : fill(text.item, { id: row.itemId }))}{row.rank && ` · ${row.rank}`}
            <div className='progression-caption'>
                {dictionaryLabel(text.evidence, row.evidence, text.unknown)}
                {row.observedAt && ` · ${fill(text.seen, { age: formatRelative(row.observedAt, undefined, locale) })}`}
            </div>
        </th>
        <td>{row.benefit == null ? text.unknown : fill(row.kind === 'bags' ? text.slots : text.score, { amount: number(row.benefit) })}</td>
        <td>{owned ? '—' : row.costCopper == null ? text.unknown : formatCopper(row.costCopper, locale)}</td>
        <td>{owned ? '—' : walletCoverage(row.covered, text)}</td>
        <td>{owned ? '—' : row.replaceDays == null ? text.unknown : number(row.replaceDays)}</td>
        <td>{dictionaryLabel(text.verdicts, row.verdict, text.unknown)}</td>
    </tr>;
};

const InvestmentRows = ({ options }: { options: InvestmentOption[] }) => {
    const text = useTranslation(investmentText);
    return <>{Object.entries(text.kinds).map(([kind, title]) => {
        const rows = options.filter(option => option.kind === kind);
        return <div key={kind} className='progression-stack progression-stack--tight'>
            <h3 className='progression-subheading'>{title}</h3>
            {rows.length === 0 ? <p className='progression-text progression-muted'>{text.empty}</p> : (
                <NativeCardTable aria-label={title} layout='scroll'>
                    <thead><tr>{Object.values(text.columns).map(column => <th key={column} scope='col'>{column}</th>)}</tr></thead>
                    <tbody>{rows.map(row => <InvestmentRow key={JSON.stringify([row.name, row.rank, row.itemId])} row={row} />)}</tbody>
                </NativeCardTable>
            )}
        </div>;
    })}</>;
};

export const LevelingInvestmentPanel = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const [horizonDays, setHorizonDays] = useState(7);
    const horizonId = useId();
    const text = useTranslation(investmentText);
    const { fill, locale, number } = useMessageFormat();
    const [result] = LevelingInvestmentForCharacter.use({ workspaceId, characterId, horizonDays });
    const [data] = result.data;
    const rate = (value?: number | null) => value == null ? text.unknown : `${value < 0 ? '−' : ''}${formatCopper(Math.abs(value), locale)}`;
    return <FoldedPanel title={text.title}>
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!data} emptyMessage={text.none}>
            {data && <div className='progression-stack'>
                {data.isDemo && <div><Tag severity='secondary' value={text.demo} /></div>}
                <TrainingBudgetLine budget={data.budget} />
                <p className='progression-text'>{fill(text.pace, { low: rate(data.lowNetCopperPerDay), high: rate(data.highNetCopperPerDay) })}</p>
                <div className='progression-field progression-field--inline'>
                    <label id={`${horizonId}-label`} htmlFor={horizonId}>{text.horizon}</label>
                    <Dropdown<number | null> id={horizonId} aria-labelledby={`${horizonId}-label`} placeholder='' value={horizonDays}
                        onChange={value => setHorizonDays(value ?? horizonDays)}
                        options={[1, 7, 14, 30].map(days => ({ value: days, label: number(days) }))} />
                </div>
                <p className='progression-text progression-muted'>{text.method}</p>
                <p className='progression-text progression-muted'>{text.sources}</p>
                <InvestmentRows options={data.options} />
            </div>}
        </QueryState>
    </FoldedPanel>;
};
