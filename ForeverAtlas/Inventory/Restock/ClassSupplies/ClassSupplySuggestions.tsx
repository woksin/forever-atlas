import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button, Stack, Typography } from '@mui/material';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ClassSuppliesForCharacter } from './ClassSupplyQuery';
import { classSupplyText } from './classSupplyText';

const kinds = ['shard', 'healthstone', 'food', 'water', 'arrows', 'bullets'] as const;

export const ClassSupplySuggestions = ({ workspaceId, characterId, selectedIds, disabled, onAdd }: {
    workspaceId: Guid; characterId: string; selectedIds: string[]; disabled: boolean;
    onAdd: (itemId: number, name: string, quantity: number) => void;
}) => {
    const [query] = ClassSuppliesForCharacter.use({ workspaceId, characterId: Guid.parse(characterId) });
    const text = useTranslation(classSupplyText);
    const format = useMessageFormat();
    const data = query.data;
    if (data?.workspaceId?.toString() !== workspaceId.toString() || data?.characterId?.toString() !== characterId || !data.rows.length) return null;
    const number = new Intl.NumberFormat(format.locale);
    const count = (value?: number) => value == null ? text.unknown : number.format(value);

    return (
        <Stack spacing={0.5}>
            <Typography variant='subtitle2'>{text.title}</Typography>
            <Typography variant='body2' color='text.secondary'>{format.fill(text.ages, {
                bags: formatRelative(data.bags.observedAt, undefined, format.locale), bank: formatRelative(data.bank.observedAt, undefined, format.locale),
            })}</Typography>
            {data.rows.map(row => {
                const kind = kinds.find(kind => kind === row.kind);
                const name = row.name ?? (kind ? text[kind] : text.unknown);
                const quantity = row.suggestedTarget;
                return <Stack key={row.itemId} direction='row' alignItems='center' spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
                    <Typography variant='body2'>{name} (#{row.itemId}) · {format.fill(text.count, { bags: count(row.bags), bank: count(row.bank) })}</Typography>
                    {quantity != null && <Button type='button' size='small' disabled={disabled || selectedIds.includes(String(row.itemId))}
                        aria-label={format.fill(text.adding, { quantity: number.format(quantity), item: name })} onClick={() => onAdd(row.itemId, name, quantity)}>
                        {format.fill(text.add, { quantity: number.format(quantity) })}
                    </Button>}
                </Stack>;
            })}
        </Stack>
    );
};
