import { ExportAudience } from '../../Exporting/ExportNotice';
import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Alert, Autocomplete, Button, MenuItem, Paper, Stack, TextField, Typography, createFilterOptions } from '@mui/material';
import { useNow } from '../../Agenda/useNow';
import { PrintActions } from '../../Design/PrintActions';
import { QueryState } from '../../Design/QueryState';
import { formatRelative } from '../../Design/format';
import { isItemIdLabel, useItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { parsePrice } from '../marketFormat';
import { TradeChatStocksInWorkspace, type TradeChatAsk, type TradeChatStack } from './Stacks/Stacks';
import { chatItemName, chatLimit, chatMoney, readChatLimit, rememberChatLimit, splitChatLines, type ChatDirection } from './tradeChatLine';
import { tradeChatText } from './tradeChatText';

interface Choice { key: string; item: string; label: string; stack: TradeChatStack }
interface StackPick { key: string; label: string; price: string }
interface PricedPick extends StackPick {
    choice?: Choice;
    ask?: TradeChatAsk | null;
    effectivePrice?: string;
    bound: boolean;
}
const filterOptions = createFilterOptions<Choice>({ limit: 50, stringify: option => `${option.label} ${option.stack.itemId}` });
const formatAsk = (ask: TradeChatAsk) => ask.lowCopper === ask.highCopper
    ? chatMoney(ask.lowCopper) : `${chatMoney(ask.lowCopper)}–${chatMoney(ask.highCopper)}`;

const validCopper = (copper?: number): copper is number => copper !== undefined && Number.isSafeInteger(copper) && copper > 0;

const pricePick = (pick: StackPick, choice: Choice | undefined, direction: ChatDirection): PricedPick => {
    const ask = choice?.stack.ownAsk;
    const manual = parsePrice(pick.price);
    const effectivePrice = pick.price.trim() ? (validCopper(manual) ? chatMoney(manual) : undefined) : (ask ? formatAsk(ask) : undefined);
    return { ...pick, choice, ask, effectivePrice, bound: direction === 'WTS' && choice?.stack.bound === true };
};

const TradeChatPick = ({ row, age, onEdit, onRemove }: {
    row: PricedPick; age: (at: Date | null | undefined) => string; onEdit: (price: string) => void; onRemove: () => void;
}) => {
    const text = useTranslation(tradeChatText);
    const format = useMessageFormat();
    const observedAt = row.choice?.stack.observedAt;
    const stackAge = observedAt ? format.fill(text.seen, { age: age(observedAt) }) : text.undated;
    const ask = row.ask;
    const askText = ask ? format.fill(text.ownAsk, { range: formatAsk(ask), age: age(ask.oldestObservedAt) }) : text.noAsk;
    return <Stack spacing={0.5}>
        <Typography variant='body1'>{row.label}</Typography>
        <Typography variant='body2' color='text.secondary'>{row.choice ? stackAge : text.changed}</Typography>
        {row.bound && <Alert severity='warning'>{text.bound}</Alert>}
        {row.choice && <Typography variant='body2'>{askText}</Typography>}
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
            {row.choice && <TextField size='small' label={text.price} value={row.price} error={!row.effectivePrice}
                helperText={ask ? `${text.override} ${text.priceHint}` : text.priceHint} onChange={event => onEdit(event.target.value)} />}
            <Button size='small' sx={{ alignSelf: 'flex-start' }} onClick={onRemove}>{text.remove}</Button>
        </Stack>
    </Stack>;
};

const ChatLines = ({ rows, direction, limit }: { rows: PricedPick[]; direction: ChatDirection; limit?: number }) => {
    const text = useTranslation(tradeChatText);
    const format = useMessageFormat();
    if (rows.some(row => row.choice && !row.effectivePrice)) return <Alert severity='info'>{text.needPrice}</Alert>;
    if (limit === undefined || rows.some(row => !row.choice || row.bound)) return null;
    const { lines, tooLong } = splitChatLines(direction,
        // Observed catalog labels are imported strings; only the numeric item ID leaves the workspace.
        rows.map(row => `${row.choice!.stack.quantity}x #${row.choice!.stack.itemId} @ ${row.effectivePrice} ea`), limit);
    if (tooLong.length) return <Alert severity='warning'>
        {tooLong.map(index => <div key={rows[index].key}>{format.fill(text.tooLong, { item: rows[index].choice!.item })}</div>)}
    </Alert>;
    if (!lines.length) return null;
    return <Stack spacing={1}>
        <Typography component='h3' variant='h6'>{text.lines}</Typography>
        {lines.map((line, index) => <Stack key={`${index}:${line}`} spacing={0.5}>
            <PrintActions audience={ExportAudience.Shareable} text={line} print={false} />
        </Stack>)}
    </Stack>;
};

export const TradeChatPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(tradeChatText);
    const format = useMessageFormat();
    const now = useNow();
    const names = useItemNames(workspaceId);
    const [stock] = TradeChatStocksInWorkspace.use({ workspaceId });
    const [direction, setDirection] = useState<ChatDirection>('WTS');
    const [limitText, setLimitText] = useState(readChatLimit);
    const [picked, setPicked] = useState<StackPick[]>([]);
    const limit = chatLimit(limitText);
    const age = (at: Date | null | undefined) => formatRelative(at ?? undefined, now, format.locale);
    const available = stock.data.find(row => row.workspaceId.toString() === workspaceId.toString())?.stacks ?? [];
    const choices = available.flatMap(stack => {
        const observed = names.get(stack.itemId)?.name;
        if (!observed || isItemIdLabel(stack.itemId, observed)) return [];
        const item = chatItemName(observed);
        if (!item) return [];
        const location = stack.location === 'bags' ? text.bags : text.bank;
        return [{ key: stack.key, item, label: `${stack.quantity}× ${item} · ${stack.character} · ${location}`, stack }];
    });
    const byKey = new Map(choices.map(choice => [choice.key, choice]));
    const selected = new Set(picked.map(row => row.key));
    const rows = picked.map(pick => pricePick(pick, byKey.get(pick.key), direction));
    const editPrice = (key: string, price: string) => setPicked(previous => previous.map(pick => pick.key === key ? { ...pick, price } : pick));
    const removePick = (key: string) => setPicked(previous => previous.filter(pick => pick.key !== key));

    return <Paper component='section' variant='outlined' sx={{ p: 2 }}>
        <Stack spacing={1.5}>
            <Typography component='h2' variant='h2'>{text.title}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.intro}</Typography>
            <QueryState {...stock} isEmpty={!choices.length && !picked.length} emptyMessage={text.noStacks}>
                <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5}>
                    <TextField select size='small' label={text.direction} value={direction} onChange={event => setDirection(event.target.value === 'WTB' ? 'WTB' : 'WTS')}>
                        <MenuItem value='WTS'>{text.sell}</MenuItem><MenuItem value='WTB'>{text.buy}</MenuItem>
                    </TextField>
                    <TextField size='small' fullWidth label={text.limit} value={limitText} helperText={text.limitHint} error={limit === undefined}
                        slotProps={{ htmlInput: { inputMode: 'numeric', maxLength: 4 } }} onChange={event => {
                            const next = event.target.value;
                            setLimitText(next);
                            const validLimit = chatLimit(next);
                            if (validLimit !== undefined) rememberChatLimit(validLimit);
                        }} />
                </Stack>
                <Autocomplete size='small' value={null} options={choices.filter(choice => !selected.has(choice.key))} filterOptions={filterOptions}
                    getOptionKey={choice => choice.key} getOptionLabel={choice => choice.label} onChange={(_, choice) => {
                        if (choice) setPicked(previous => [...previous, { key: choice.key, label: choice.label, price: '' }]);
                    }} renderInput={params => <TextField {...params} label={text.stack} />} />
                {rows.map(row => <TradeChatPick key={row.key} row={row} age={age}
                    onEdit={price => editPrice(row.key, price)} onRemove={() => removePick(row.key)} />)}
                <ChatLines rows={rows} direction={direction} limit={limit} />
            </QueryState>
        </Stack>
    </Paper>;
};
