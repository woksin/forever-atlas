import { useTranslation } from '@cratis/arc.react';
import { Tag } from '@cratis/components/Display';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import type { LentAndOwedEntry } from './Listing/LentAndOwedEntry';
import type { LentAndOwedRow } from './Listing/LentAndOwedRow';
import { LoanReminder } from './Listing/LoanReminder';
import { LoanDirection } from './LoanDirection';
import { LoanKind } from './LoanKind';
import { LoanResolution } from './LoanResolution';
import { lentAndOwedText } from './lentAndOwedText';

export const LentAndOwedLine = ({ entry, row }: { entry: LentAndOwedEntry; row?: LentAndOwedRow }) => {
    const text = useTranslation(lentAndOwedText);
    const format = useMessageFormat();
    const { terms } = entry;
    const subject = terms.kind === LoanKind.gold ? format.fill(text.copperValue, { amount: terms.copper ?? 0 })
        : terms.kind === LoanKind.item ? format.fill(text.itemValue, {
            quantity: terms.quantity ?? 0, item: terms.itemName ?? format.fill(text.itemIdValue, { id: terms.itemId ?? 0 }),
        }) : terms.favour ?? '';
    const reminder = row?.reminder;
    const resolution = entry.resolution === LoanResolution.returned ? text.returned : entry.resolution === LoanResolution.forgiven ? text.forgiven
        : entry.resolution === LoanResolution.writtenOff ? text.writtenOff : undefined;
    const age = row && new Intl.RelativeTimeFormat(format.locale, { numeric: 'auto' }).format(-row.ageDays, 'day');
    const due = terms.returnBy && new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium', timeZone: 'UTC' })
        .format(new Date(`${terms.returnBy}T00:00:00Z`));

    return <div className='agenda-inline agenda-item-row'>
        {reminder === LoanReminder.overdue && <Tag severity='danger' value={text.overdue} />}
        {reminder === LoanReminder.dueSoon && <Tag severity='warn' value={text.dueSoon} />}
        {resolution && <Tag severity='secondary' value={resolution} />}
        <div className='agenda-row-body'>
            <p className='agenda-text'>{format.fill(text.row, {
                direction: terms.direction === LoanDirection.lent ? text.lent : text.borrowed, name: terms.counterparty, subject,
            })}</p>
            {age && <p className='agenda-text agenda-secondary'>{format.fill(text.age, { age })}</p>}
            {due && <p className='agenda-text agenda-secondary'>{format.fill(text.returnByValue, { date: due })}</p>}
            {terms.note && <p className='agenda-text agenda-secondary'>{terms.note}</p>}
        </div>
    </div>;
};
