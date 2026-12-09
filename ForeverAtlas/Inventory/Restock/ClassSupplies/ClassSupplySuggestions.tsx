import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ClassSuppliesForCharacter } from './ClassSupplies';
import { classSupplyText } from './classSupplyText';

const kinds = ['shard', 'healthstone', 'food', 'water', 'arrows', 'bullets'] as const;

export const ClassSupplySuggestions = ({ workspaceId, characterId, selectedIds, disabled, onAdd }: {
    workspaceId: Guid; characterId: string; selectedIds: string[]; disabled: boolean;
    onAdd: (itemId: number, name: string, quantity: number) => void;
}) => {
    const [query] = ClassSuppliesForCharacter.use({ workspaceId, characterId: Guid.parse(characterId) });
    const text = useTranslation(classSupplyText);
    const format = useMessageFormat();
    const data = query.isReady && query.hasData ? query.data : undefined;
    if (data?.workspaceId?.toString() !== workspaceId.toString() || data?.characterId?.toString() !== characterId || !data.rows.length) return null;
    const number = new Intl.NumberFormat(format.locale);
    const count = (value?: number) => value == null ? text.unknown : number.format(value);

    return (
        <section className='grid gap-1 text-sm'>
            <h3 className='font-medium'>{text.title}</h3>
            <p className='text-[color:var(--cratis-text-color-secondary)]'>{format.fill(text.ages, {
                bags: formatRelative(data.bags.observedAt, undefined, format.locale), bank: formatRelative(data.bank.observedAt, undefined, format.locale),
            })}</p>
            <ul role='list' className='grid gap-1'>
                {data.rows.map(row => {
                    const kind = kinds.find(kind => kind === row.kind);
                    const name = row.name ?? (kind ? text[kind] : text.unknown);
                    const quantity = row.suggestedTarget;
                    return <li key={row.itemId} className='flex flex-wrap items-center gap-2'>
                        <span>{name} (#{row.itemId}) · {format.fill(text.count, { bags: count(row.bags), bank: count(row.bank) })}</span>
                        {quantity != null && <Button type='button' variant='ghost' size='small' disabled={disabled || selectedIds.includes(String(row.itemId))}
                            aria-label={format.fill(text.adding, { quantity: number.format(quantity), item: name })} onClick={() => onAdd(row.itemId, name, quantity)}>
                            {format.fill(text.add, { quantity: number.format(quantity) })}
                        </Button>}
                    </li>;
                })}
            </ul>
        </section>
    );
};
