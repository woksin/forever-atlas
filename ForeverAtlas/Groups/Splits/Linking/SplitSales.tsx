import { useState } from 'react';
import { Button, Surface } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { copper, integer, type SplitSectionProps } from '../splitScreenTypes';
import { LinkGroupSplitSale, UnlinkGroupSplitSale } from './Linking';
import type { SplitCandidates } from './SplitCandidates';
import { SplitSaleSource } from './SplitSaleSource';

const sourceNames = {
    [SplitSaleSource.auctionMail]: 'Auction sale', [SplitSaleSource.farmSession]: 'Farm sale',
    [SplitSaleSource.capturedVendor]: 'Vendor (captured value)', [SplitSaleSource.typedVendor]: 'Vendor (typed)',
    [SplitSaleSource.farmVendor]: 'Vendor (farm session)'
};

export const SplitSales = ({ details, ids, run, candidates }: SplitSectionProps & { candidates: SplitCandidates }) => {
    const [item, setItem] = useState('');
    const [quantity, setQuantity] = useState('1');
    const [typed, setTyped] = useState('');
    const [vendorId, setVendorId] = useState(() => Guid.create());
    const [link] = LinkGroupSplitSale.use();
    const [unlink] = UnlinkGroupSplitSale.use();
    const available = details.items.find(row => row.itemId === Number(item));
    const vendor = candidates.vendors.find(row => row.itemId === Number(item));
    return <Surface className='split-card'>
        <h2>Proceeds</h2>
        <p>Confirm each sale yourself. A matching item ID does not mean the sale belongs to the group.</p>
        <ul className='split-list'>{candidates.sales.map(({ sale, auctionId, farmCashIndex }) => <li className='split-row' key={sale.key}>
            <span>{sourceNames[sale.source]} · item #{sale.itemId} × {sale.quantity} · net {copper(sale.grossCopper - sale.feeCopper)} · returned deposit {copper(sale.returnedDepositCopper)}</span>
            <Button variant='outline' onClick={() => run(() => {
                Object.assign(link, { ...ids, auctionId, farmCashIndex, vendorSaleId: undefined, itemId: undefined, quantity: undefined, typedVendorCopper: undefined });
                return link.execute();
            })}>Confirm sale</Button>
        </li>)}</ul>
        <div className='split-fields'>
            <LabeledDropdown label='Vendor item' value={item} onChange={setItem} options={[{ value: '', label: 'Choose a pot item' },
                ...details.items.filter(row => row.quantity > row.sold).map(row => ({ value: String(row.itemId), label: `Item #${row.itemId}` }))]} />
            <LabeledTextInput label='Quantity sold' value={quantity} onChange={setQuantity} inputMode='numeric' />
            <LabeledTextInput label='Total vendor copper' value={typed} onChange={setTyped} inputMode='numeric'
                help={vendor ? `Blank uses captured ${copper(vendor.unitCopper)} per item.` : 'Enter the proceeds you received.'} />
            <Button disabled={!available || !integer(quantity, 1, available.quantity - available.sold) || (typed ? !integer(typed, 1) : !vendor)}
                onClick={async () => {
                    if (await run(() => {
                        Object.assign(link, { ...ids, auctionId: undefined, farmCashIndex: undefined, vendorSaleId: vendorId, itemId: Number(item),
                            quantity: Number(quantity), typedVendorCopper: typed ? Number(typed) : undefined });
                        return link.execute();
                    })) { setTyped(''); setItem(''); setQuantity('1'); setVendorId(Guid.create()); }
                }}>Confirm vendor sale</Button>
        </div>
        <ul className='split-list'>{details.split.sales.map(sale => <li className='split-row' key={sale.key}>
            <span>{sourceNames[sale.source]} · item #{sale.itemId} × {sale.quantity} · gross {copper(sale.grossCopper)} · fee {copper(sale.feeCopper)} · deposit returned {copper(sale.returnedDepositCopper)}</span>
            <Button variant='ghost' onClick={() => run(() => {
                Object.assign(unlink, { ...ids, key: sale.key });
                return unlink.execute();
            })}>Unlink sale</Button>
        </li>)}</ul>
    </Surface>;
};
