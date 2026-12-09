// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { NativeCardTable } from '../../../Design/NativeCardTable';
import { OpportunityBookView } from './Lab';
import { useLabFormat } from './useLabFormat';
import '../opportunities.css';

export const BookDepth = ({ book }: { book: OpportunityBookView }) => {
    const { text, format, ask, copper, quantity } = useLabFormat();
    const wholeLots = book.executionMode === 'WholeLotOnly';
    return <div className='opportunities-stack'>
        <h2 className='opportunities-heading opportunities-heading--3'>{text.depth}</h2>
        <NativeCardTable aria-label={text.depth} layout='scroll'>
            <thead><tr>
                <th scope='col'>{text.unitAsk}</th>
                {wholeLots && <th scope='col'>{text.lot}</th>}
                <th scope='col' className='opportunities-align-end'>{text.units}</th>
                <th scope='col' className='opportunities-align-end'>{text.total}</th>
                <th scope='col' className='opportunities-align-end'>{text.cumulative}</th>
            </tr></thead>
            <tbody>{book.rows.map((row, index) => <tr key={row.lotId ?? index}>
                <th scope='row'>{ask(row.unitAsk)}</th>
                {wholeLots && <td>{row.lotId ?? '—'}</td>}
                <td className='opportunities-align-end opportunities-number'>{quantity(row.quantity)}</td>
                <td className='opportunities-align-end opportunities-number'>{copper(row.totalCopper)}</td>
                <td className='opportunities-align-end opportunities-number'>{copper(row.cumulativeCopper)}</td>
            </tr>)}</tbody>
        </NativeCardTable>
        <span className='opportunities-caption opportunities-muted'>{text.depthNote}</span>
        {wholeLots && <span className='opportunities-caption opportunities-muted'>
            {format.fill(text.bidOnly, { count: quantity(book.bidOnlyListings) })}
        </span>}
    </div>;
};
