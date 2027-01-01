// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { Button } from '@cratis/components/Common';
import { Tag } from '@cratis/components/Display';
import { SectionSignTag } from '../../../Design/SectionSignTag';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { useBreakpointDown } from '../../../Design/useMediaQuery';
import { EntityCardTrigger } from '../../../Layout/Cards/EntityCard';
import type { useTablePreferences } from '../../../Layout/TablePreferences/useTablePreferences';
import { ItemLabel, itemName, type ItemNames } from '../../ItemCatalog/Listing/ItemLabel';
import { useInventoryLabels } from '../../useInventoryLabels';
import type { ItemTotal } from '../Search/Search';
import { isInventoryTotalSummaryValue } from './isInventoryTotalSummaryValue';

type TablePreferences = ReturnType<typeof useTablePreferences>;

interface TotalsTableProps {
    totals: ItemTotal[];
    names?: ItemNames;
    selectedItemId?: number;
    onSelect: (itemId: number) => void;
    table: TablePreferences;
}

const valuesOf = (total: ItemTotal) => ({
    known: total.knownQuantity, stale: total.staleQuantity, transferable: total.transferableQuantity,
    equipped: total.equippedQuantity, mail: total.mailQuantity, mailbox: total.mailboxAvailableQuantity,
    listed: total.listedQuantity, recoverable: total.recoverableListingQuantity, reserve: total.reserveQuantity,
    earmark: total.earmark, available: total.availableAfterReserve, holders: total.holderCount,
});

type ColumnId = 'item' | keyof ReturnType<typeof valuesOf>;
interface Column { id: ColumnId; label: string }

const TotalRow = ({ total, names, selected, onSelect, columns, phone }: {
    total: ItemTotal;
    names?: ItemNames;
    selected: boolean;
    onSelect: (itemId: number) => void;
    columns: Column[];
    phone: boolean;
}) => {
    const { text, format, qty } = useInventoryLabels();
    const [open, setOpen] = useState(false);
    const signId = useId();
    const name = itemName(total.itemId, names, total.itemName);
    const values = valuesOf(total);
    const cells = columns.flatMap(({ id, label }) => id === 'item' ? [] : [{ id, label, value: values[id] }]);
    const details = phone ? cells.filter(({ id, value }) => !isInventoryTotalSummaryValue(id, value)) : [];
    const inDetails = new Set(details.map(({ id }) => id));
    const hiddenShortfall = total.reserveShortfall > 0 && inDetails.has('reserve');
    const display = (id: keyof typeof values, value: number | string | undefined) => {
        if (value == null) return text.common.unknown;
        if (typeof value === 'string') return value || text.common.dash;
        if ((id === 'recoverable' || id === 'reserve') && value === 0) return text.common.dash;
        if ((id === 'transferable' || id === 'available') && total.isLowerBound) return format.fill(text.totals.atLeast, { value: qty(value) });
        return id === 'holders' ? value : qty(value);
    };

    const valueWithWarning = ({ id, value }: typeof cells[number]) => <>
        {display(id, value)}
        {id === 'reserve' && total.reserveShortfall > 0 && <Tag severity='warn' value={format.fill(text.totals.shortBy, { count: total.reserveShortfall })} />}
    </>;

    return <tr className='inventory-table__selectable' data-selected={selected ? 'true' : undefined}>
        <th scope='row'>
            <Button size='small' variant='ghost' pt={{ root: { className: 'inventory-select-button' } }} aria-pressed={selected}
                onClick={() => onSelect(total.itemId)}><ItemLabel itemId={total.itemId} names={names} fallback={total.itemName} /></Button>
            <EntityCardTrigger entity={{ kind: 'item', id: String(total.itemId) }} name={name} />
        </th>
        {cells.map(cell => <td key={cell.id} hidden={inDetails.has(cell.id)}>
            {!inDetails.has(cell.id) && valueWithWarning(cell)}
        </td>)}
        {phone && <td className='inventory-total-details'>
            {details.length > 0 && <details open={open} onToggle={event => setOpen(event.currentTarget.open)}>
                <summary aria-label={format.fill(text.totals.detailsFor, { item: name })} aria-describedby={hiddenShortfall ? signId : undefined}>
                    {text.totals.details}{hiddenShortfall && <span id={signId}><SectionSignTag sign='problem' /></span>}
                </summary>
                <dl className='inventory-total-details__values'>
                    {details.map(cell => <div key={cell.id}>
                        <dt>{cell.label}</dt><dd>{valueWithWarning(cell)}</dd>
                    </div>)}
                </dl>
            </details>}
        </td>}
    </tr>;
};

export const TotalsTable = ({ totals, names, selectedItemId, onSelect, table }: TotalsTableProps) => {
    const { text } = useInventoryLabels();
    const phone = useBreakpointDown('sm');
    const { sortBy, direction } = table.preferences;
    const columns = table.definition.columnIds.flatMap((id, index) => table.isVisible(id)
        ? [{ id: id as ColumnId, label: text.totals.headings[index] }] : []);

    return <NativeCardTable layout='brief' regionClassName='inventory-table-region' aria-label={text.totals.aria}>
        <thead><tr>
            {columns.map(({ id, label }) => <th scope='col' key={id} aria-sort={sortBy === id ? (direction === 'asc' ? 'ascending' : 'descending') : undefined}>{label}</th>)}
            {phone && <th scope='col' />}
        </tr></thead>
        <tbody>{totals.map(total => <TotalRow key={total.itemId} total={total} names={names} selected={total.itemId === selectedItemId}
            onSelect={onSelect} columns={columns} phone={phone} />)}</tbody>
    </NativeCardTable>;
};
