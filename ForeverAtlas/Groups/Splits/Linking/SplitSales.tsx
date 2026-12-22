import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { money, integer, type SplitSectionProps } from '../splitScreenTypes';
import { LinkGroupSplitSale, UnlinkGroupSplitSale } from './Linking';
import type { SplitCandidates } from './SplitCandidates';
import { SplitSaleSource } from './SplitSaleSource';
import { splitText } from '../splitText';
import '../../../Agenda/agenda.css';

export const SplitSales = ({ details, ids, run, candidates }: SplitSectionProps & { candidates: SplitCandidates }) => {
    const text = useTranslation(splitText);
    const format = useMessageFormat();
    const amount = (value: number) => money(value, format.locale);
    const sourceNames = {
        [SplitSaleSource.auctionMail]: text.sources.auctionMail, [SplitSaleSource.farmSession]: text.sources.farmSession,
        [SplitSaleSource.capturedVendor]: text.sources.capturedVendor, [SplitSaleSource.typedVendor]: text.sources.typedVendor,
        [SplitSaleSource.farmVendor]: text.sources.farmVendor
    };
    const [item, setItem] = useState('');
    const [quantity, setQuantity] = useState('1');
    const [typed, setTyped] = useState('');
    const [vendorId, setVendorId] = useState(() => Guid.create());
    const [link] = LinkGroupSplitSale.use();
    const [unlink] = UnlinkGroupSplitSale.use();
    const available = details.items.find(row => row.itemId === Number(item));
    const vendor = candidates.vendors.find(row => row.itemId === Number(item));
    return <Surface className='split-card'>
        <h2 className='agenda-heading'>{text.proceeds}</h2>
        <p>{text.proceedsHint}</p>
        <ul className='split-list'>{candidates.sales.map(({ sale, auctionId, farmCashIndex }) => <li className='split-row' key={sale.key}>
            <span>{format.fill(text.candidateSale, { source: sourceNames[sale.source], item: sale.itemId, quantity: sale.quantity,
                net: amount(sale.grossCopper - sale.feeCopper), deposit: amount(sale.returnedDepositCopper) })}</span>
            <Button variant='outline' onClick={() => run(() => {
                Object.assign(link, { ...ids, auctionId, farmCashIndex, vendorSaleId: undefined, itemId: undefined, quantity: undefined, typedVendorCopper: undefined });
                return link.execute();
            })}>{text.confirmSale}</Button>
        </li>)}</ul>
        <div className='split-fields'>
            <LabeledDropdown label={text.vendorItem} value={item} onChange={setItem} options={[{ value: '', label: text.choosePotItem },
                ...details.items.filter(row => row.quantity > row.sold).map(row => ({ value: String(row.itemId), label: format.fill(text.item, { item: row.itemId }) }))]} />
            <LabeledTextInput label={text.quantitySold} value={quantity} onChange={setQuantity} inputMode='numeric' />
            <LabeledTextInput label={text.vendorTotal} value={typed} onChange={setTyped} inputMode='numeric'
                help={vendor ? format.fill(text.capturedHelp, { amount: amount(vendor.unitCopper) }) : text.typedHelp} />
            <Button disabled={!available || !integer(quantity, 1, available.quantity - available.sold) || (typed ? !integer(typed, 1) : !vendor)}
                onClick={async () => {
                    if (await run(() => {
                        Object.assign(link, { ...ids, auctionId: undefined, farmCashIndex: undefined, vendorSaleId: vendorId, itemId: Number(item),
                            quantity: Number(quantity), typedVendorCopper: typed ? Number(typed) : undefined });
                        return link.execute();
                    })) { setTyped(''); setItem(''); setQuantity('1'); setVendorId(Guid.create()); }
                }}>{text.confirmVendor}</Button>
        </div>
        <ul className='split-list'>{details.split.sales.map(sale => <li className='split-row' key={sale.key}>
            <span>{format.fill(text.linkedSale, { source: sourceNames[sale.source], item: sale.itemId, quantity: sale.quantity,
                gross: amount(sale.grossCopper), fee: amount(sale.feeCopper), deposit: amount(sale.returnedDepositCopper) })}</span>
            <Button variant='ghost' onClick={() => run(() => {
                Object.assign(unlink, { ...ids, key: sale.key });
                return unlink.execute();
            })}>{text.unlink}</Button>
        </li>)}</ul>
    </Surface>;
};
