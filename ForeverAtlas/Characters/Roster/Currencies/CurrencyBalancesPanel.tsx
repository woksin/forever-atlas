// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Surface } from '@cratis/components/Common';
import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';
import { formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { charactersText } from '../../charactersText';
import { CurrencyBalancesOnCharacter } from '../Detail/Detail';
import './Currencies.css';

export const CurrencyBalancesPanel = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const { currencies: text } = useTranslation(charactersText);
    const format = useMessageFormat();
    const heading = useId();
    const [result] = CurrencyBalancesOnCharacter.use({ workspaceId, id: characterId });
    const snapshot = result.isReady && result.hasData ? result.data : undefined;
    const hasBalances = snapshot?.completeness !== SectionCompleteness.unknown && !!snapshot?.balances?.length;
    const age = snapshot?.observedAt ? formatRelative(snapshot.observedAt, undefined, format.locale) : text.undated;

    return (
        <Surface as='section' className='currency-panel' aria-labelledby={heading}>
            <h2 id={heading} className='currency-panel__title'>{text.title}</h2>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized}
                isSuccess={result.isSuccess} isEmpty={!hasBalances}
                emptyMessage={snapshot?.completeness === SectionCompleteness.complete ? format.fill(text.knownEmpty, { age }) : text.noBalances}>
                <p className='currency-panel__text currency-panel__text--secondary'>{format.fill(text.provenance, { age, source: snapshot?.source ?? text.unknown })}</p>
                {snapshot?.completeness === SectionCompleteness.partial && <p className='currency-panel__text currency-panel__text--secondary'>{text.partial}</p>}
                <div className='currency-scroll' role='region' aria-labelledby={heading} tabIndex={0}>
                    <table className='currency-table' aria-labelledby={heading}>
                        <thead><tr>
                            <th scope='col'>{text.currency}</th>
                            <th scope='col' className='currency-table__number'>{text.quantity}</th>
                            <th scope='col' className='currency-table__number'>{text.maximum}</th>
                        </tr></thead>
                        <tbody>
                            {snapshot?.balances?.map(balance => (
                                <tr key={balance.currencyId}>
                                    <th scope='row'>
                                        {balance.name?.trim() ? format.fill(text.namedId, { name: balance.name, id: balance.currencyId }) : format.fill(text.unnamedId, { id: balance.currencyId })}
                                    </th>
                                    <td className='currency-table__number'>{format.number(balance.quantity)}</td>
                                    <td className='currency-table__number'>{balance.maxQuantity == null ? text.unknown : format.number(balance.maxQuantity)}</td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                </div>
            </QueryState>
        </Surface>
    );
};
