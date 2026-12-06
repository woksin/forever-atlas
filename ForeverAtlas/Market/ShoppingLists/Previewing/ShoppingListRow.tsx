import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Button, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { ShoppingListPreviewItem } from './Previewing';
import { shoppingListsText } from './shoppingListsText';

export type Destination = 'skip' | 'wanted' | 'watch' | 'restock';
export type Choice = Record<Exclude<Destination, 'skip'>, boolean>;

interface ShoppingListRowProps {
    item: ShoppingListPreviewItem;
    destinations: Record<Destination, string>;
    listDefault: Destination;
    choices: Choice;
    existingRestock: boolean;
    disabled: boolean;
    confirmed: boolean;
    failed: boolean;
    onConfirm: (destination: Destination, quantity: number) => void;
}

export const ShoppingListRow = ({ item, destinations, listDefault, choices, existingRestock, disabled, confirmed, failed, onConfirm }: ShoppingListRowProps) => {
    const text = useTranslation(shoppingListsText);
    const format = useMessageFormat();
    const [destination, setDestination] = useState<Destination | ''>('');
    const [quantity, setQuantity] = useState(item.quantity == null ? '' : String(item.quantity));
    const target = destination || listDefault;
    const count = Number(quantity);
    const validQuantity = /^[0-9]{1,7}$/.test(quantity) && count > 0 && count <= 1_000_000;
    const canConfirm = !disabled && !confirmed && item.itemId != null && target !== 'skip' && choices[target] &&
        (target !== 'restock' || (!existingRestock && validQuantity));

    return <Paper variant='outlined' sx={{ p: 1.5 }}>
        <Stack spacing={1}>
            <Typography sx={{ overflowWrap: 'anywhere' }}>
                {item.itemId == null ? text.unresolved : item.itemName || format.fill(text.itemId, { id: item.itemId })}
                {item.quantity != null && ` · ${format.fill(text.sourceQuantity, { quantity: item.quantity })}`}
            </Typography>
            <Typography variant='body2' color='text.secondary' sx={{ overflowWrap: 'anywhere' }}>{item.source}</Typography>
            {item.itemId != null && !item.observed && <Typography variant='body2' color='text.secondary'>{text.notObserved}</Typography>}
            {confirmed ? <Typography color='success.main'>{text.confirmed}</Typography> : item.itemId != null && <>
                <Stack direction={{ xs: 'column', lg: 'row' }} spacing={1}>
                    <TextField select size='small' fullWidth label={text.itemTarget} value={destination || 'default'} disabled={disabled}
                        onChange={event => setDestination(event.target.value === 'default' ? '' : event.target.value as Destination)}>
                        <MenuItem value='default'>{text.useDefault} · {destinations[listDefault]}</MenuItem>
                        {Object.entries(destinations).map(([value, label]) => <MenuItem key={value} value={value}>{label}</MenuItem>)}
                    </TextField>
                    {target === 'restock' && <TextField size='small' fullWidth label={text.targetQuantity} value={quantity} disabled={disabled}
                        onChange={event => setQuantity(event.target.value)} slotProps={{ htmlInput: { inputMode: 'numeric', maxLength: 7 } }} />}
                    <Button variant='outlined' disabled={!canConfirm} sx={{ flexShrink: 0 }} onClick={() => onConfirm(target, count)}>{text.confirm}</Button>
                </Stack>
                {target === 'restock' && existingRestock && <Alert severity='info'>{text.existingRestock}</Alert>}
                {failed && <Alert severity='error'>{text.saveFailed}</Alert>}
            </>}
        </Stack>
    </Paper>;
};
