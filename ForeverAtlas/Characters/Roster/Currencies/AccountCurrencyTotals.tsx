// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Surface } from '@cratis/components/Common';
import { formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { charactersText } from '../../charactersText';
import { CurrencyTotalsInWorkspace } from './AccountCurrencyTotal';
import './Currencies.css';

export const AccountCurrencyTotals = ({ workspaceId }: { workspaceId: Guid }) => {
    const { currencies: text, detail } = useTranslation(charactersText);
    const format = useMessageFormat();
    const heading = useId();
    const [result] = CurrencyTotalsInWorkspace.use({ workspaceId });
    const totals = result.data ?? [];

    return (
        <Surface as='section' className='currency-panel' aria-labelledby={heading}>
            <h2 id={heading} className='currency-panel__title'>{text.totalsTitle}</h2>
            <p className='currency-panel__text currency-panel__text--secondary'>{text.totalsNote}</p>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized}
                isSuccess={result.isSuccess} isEmpty={totals.length === 0} emptyMessage={text.noTotals}>
                <div className='currency-scroll' role='region' aria-labelledby={heading} tabIndex={0}>
                    <table className='currency-table' aria-labelledby={heading}>
                        <thead><tr>
                            <th scope='col'>{text.currency}</th>
                            <th scope='col'>{text.account}</th>
                            <th scope='col' className='currency-table__number'>{text.total}</th>
                            <th scope='col'>{text.coverage}</th>
                            <th scope='col'>{text.age}</th>
                        </tr></thead>
                        <tbody>
                            {totals.map(row => (
                                <tr key={JSON.stringify([row.accountAlias, row.region, row.ruleset, row.isDemo, row.currencyId])}>
                                    <th scope='row'>
                                        {row.name?.trim() ? format.fill(text.namedId, { name: row.name, id: row.currencyId }) : format.fill(text.unnamedId, { id: row.currencyId })}
                                    </th>
                                    <td className='currency-table__wrap'>
                                        {row.accountAlias} · {row.region} / {row.ruleset}{row.isDemo && ` · ${detail.demoData}`}
                                    </td>
                                    <td className='currency-table__number'>{format.number(row.quantity)}</td>
                                    <td>{format.fill(text.observedCount, { count: row.charactersObserved, total: row.charactersInScope })}</td>
                                    <td>
                                        {row.oldestObservedAt ? formatRelative(row.oldestObservedAt, undefined, format.locale) : text.undated}
                                        {row.oldestObservedAt && row.hasUndatedBalances && <p className='currency-panel__text'>{text.someUndated}</p>}
                                    </td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                </div>
            </QueryState>
        </Surface>
    );
};
