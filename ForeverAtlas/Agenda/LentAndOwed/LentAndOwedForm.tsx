import { useId, useState, type FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, DatePickerInput, TextArea } from '@cratis/components/Common';
import { DateOnly } from '@cratis/fundamentals';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import type { LentAndOwedTerms } from './LentAndOwedTerms';
import { LoanDirection } from './LoanDirection';
import { LoanKind } from './LoanKind';
import { lentAndOwedText } from './lentAndOwedText';

interface Props {
    initial?: LentAndOwedTerms;
    busy: boolean;
    onSave: (terms: LentAndOwedTerms) => void;
    onCancel: () => void;
}

export const LentAndOwedForm = ({ initial, busy, onSave, onCancel }: Props) => {
    const text = useTranslation(lentAndOwedText);
    const fieldId = useId();
    const [direction, setDirection] = useState(initial?.direction ?? LoanDirection.lent);
    const [counterparty, setCounterparty] = useState(initial?.counterparty ?? '');
    const [kind, setKind] = useState(initial?.kind ?? LoanKind.gold);
    const [byId, setById] = useState(initial?.itemId != null ? 'id' : 'name');
    const [copper, setCopper] = useState(initial?.copper?.toString() ?? '');
    const [itemId, setItemId] = useState(initial?.itemId?.toString() ?? '');
    const [itemName, setItemName] = useState(initial?.itemName ?? '');
    const [quantity, setQuantity] = useState(initial?.quantity?.toString() ?? '1');
    const [favour, setFavour] = useState(initial?.favour ?? '');
    const [returnBy, setReturnBy] = useState(initial?.returnBy ? DateOnly.parse(initial.returnBy).toDate() : null);
    const [note, setNote] = useState(initial?.note ?? '');

    const save = (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        if (busy) return;
        const item = kind === LoanKind.item;
        onSave({
            direction, counterparty, kind,
            copper: kind === LoanKind.gold ? Number(copper) : undefined,
            itemId: item && byId === 'id' ? Number(itemId) : undefined,
            itemName: item && byId === 'name' ? itemName : undefined,
            quantity: item ? Number(quantity) : undefined,
            favour: kind === LoanKind.favour ? favour : undefined,
            returnBy: returnBy ? DateOnly.fromDate(returnBy).toString() : undefined,
            note: note || undefined,
        });
    };

    return <form onSubmit={save} className='agenda-stack'>
        <h3 className='agenda-heading'>{initial ? text.edit : text.add}</h3>
        <LabeledDropdown label={text.direction} value={direction} onChange={setDirection} options={[
            { value: LoanDirection.lent, label: text.lent }, { value: LoanDirection.borrowed, label: text.borrowed },
        ]} />
        <LabeledTextInput required label={text.counterparty} value={counterparty} onChange={setCounterparty} maxLength={96} />
        <LabeledDropdown label={text.kind} value={kind} onChange={setKind} options={[
            { value: LoanKind.gold, label: text.gold }, { value: LoanKind.item, label: text.item }, { value: LoanKind.favour, label: text.favour },
        ]} />
        {kind === LoanKind.gold && <WholeNumber label={text.copper} value={copper} onChange={setCopper} digits={16} />}
        {kind === LoanKind.item && <>
            <LabeledDropdown label={text.itemSource} value={byId} onChange={setById} options={[
                { value: 'name', label: text.itemName }, { value: 'id', label: text.itemId },
            ]} />
            {byId === 'id' ? <WholeNumber label={text.itemId} value={itemId} onChange={setItemId} digits={10} />
                : <LabeledTextInput required label={text.itemName} value={itemName} onChange={setItemName} maxLength={120} />}
            <WholeNumber label={text.quantity} value={quantity} onChange={setQuantity} digits={10} />
        </>}
        {kind === LoanKind.favour && <LabeledTextInput required label={text.favour} value={favour} onChange={setFavour} maxLength={240} />}
        <div className='labeled-field'>
            <label id={`${fieldId}-return`}>{text.returnBy}</label>
            <DatePickerInput aria-labelledby={`${fieldId}-return`} value={returnBy} onChange={setReturnBy} showButtonBar />
        </div>
        <div className='labeled-field'>
            <label htmlFor={`${fieldId}-note`}>{text.note}</label>
            <TextArea id={`${fieldId}-note`} value={note} onChange={setNote} maxLength={1000} rows={2} />
        </div>
        <div className='agenda-inline'>
            <Button type='submit' size='small' disabled={busy}>{text.save}</Button>
            <Button type='button' size='small' variant='ghost' disabled={busy} onClick={onCancel}>{text.cancel}</Button>
        </div>
    </form>;
};

// Preserve exact input rather than having a stepper round or clamp copper before submission.
const WholeNumber = ({ label, value, digits, onChange }: { label: string; value: string; digits: number; onChange: (value: string) => void }) =>
    <LabeledTextInput required label={label} inputMode='numeric' pattern='[0-9]+' maxLength={digits} value={value} onChange={onChange} />;
