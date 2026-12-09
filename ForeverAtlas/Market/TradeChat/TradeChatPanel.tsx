import { ExportAudience } from '../../Exporting/ExportNotice';
import { useId, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Button, ComboBox } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useNow } from '../../Agenda/useNow';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { PrintActions } from '../../Design/PrintActions';
import { QueryState } from '../../Design/QueryState';
import { formatRelative } from '../../Design/format';
import { isItemIdLabel, useItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { parsePrice } from '../marketFormat';
import { TradeChatStocksInWorkspace, type TradeChatAsk, type TradeChatStack } from './Stacks/Stacks';
import { chatItemName, chatLimit, chatMoney, readChatLimit, rememberChatLimit, splitChatLines, type ChatDirection } from './tradeChatLine';
import { tradeChatText } from './tradeChatText';
import './TradeChatPanel.css';

interface Choice { key: string; item: string; label: string; stack: TradeChatStack }
interface StackPick { key: string; label: string; price: string }
interface PricedPick extends StackPick {
    choice?: Choice;
    ask?: TradeChatAsk | null;
    effectivePrice?: string;
    bound: boolean;
}
const maxStackOptions = 50;
const matchesStack = (option: Choice, query: string) => `${option.label} ${option.stack.itemId}`.toLowerCase().includes(query.trim().toLowerCase());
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
    return <div className='trade-chat__pick'>
        <span>{row.label}</span>
        <span className='trade-chat__note'>{row.choice ? stackAge : text.changed}</span>
        {row.bound && <div role='alert'><Message severity='warn' text={text.bound} live={false} /></div>}
        {row.choice && <span className='trade-chat__small'>{askText}</span>}
        <div className='trade-chat__row'>
            {row.choice && <LabeledTextInput label={text.price} value={row.price} invalid={!row.effectivePrice}
                help={ask ? `${text.override} ${text.priceHint}` : text.priceHint} onChange={onEdit} />}
            <Button size='small' variant='ghost' className='trade-chat__remove' onClick={onRemove}>{text.remove}</Button>
        </div>
    </div>;
};

const ChatLines = ({ rows, direction, limit }: { rows: PricedPick[]; direction: ChatDirection; limit?: number }) => {
    const text = useTranslation(tradeChatText);
    const format = useMessageFormat();
    if (rows.some(row => row.choice && !row.effectivePrice)) return <div role='alert'><Message severity='info' text={text.needPrice} live={false} /></div>;
    if (limit === undefined || rows.some(row => !row.choice || row.bound)) return null;
    const { lines, tooLong } = splitChatLines(direction,
        // Observed catalog labels are imported strings; only the numeric item ID leaves the workspace.
        rows.map(row => `${row.choice!.stack.quantity}x #${row.choice!.stack.itemId} @ ${row.effectivePrice} ea`), limit);
    if (tooLong.length) return <div role='alert'><Message severity='warn' live={false}>
        {tooLong.map(index => <div key={rows[index].key}>{format.fill(text.tooLong, { item: rows[index].choice!.item })}</div>)}
    </Message></div>;
    if (!lines.length) return null;
    return <div className='trade-chat__stack'>
        <h3 className='trade-chat__subtitle'>{text.lines}</h3>
        {lines.map((line, index) => <div key={`${index}:${line}`} className='trade-chat__line'>
            <PrintActions audience={ExportAudience.Shareable} text={line} print={false} />
        </div>)}
    </div>;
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
    const [stackQuery, setStackQuery] = useState('');
    const stackId = useId();
    // The combobox reports the chosen label as input text right after a selection; the field starts over instead.
    const justPicked = useRef(false);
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

    return <section className='trade-chat'>
        <h2 className='trade-chat__title'>{text.title}</h2>
        <p className='trade-chat__note'>{text.intro}</p>
        <QueryState {...stock} hasData={stock.hasData} isEmpty={!choices.length && !picked.length} emptyMessage={text.noStacks}>
            <div className='trade-chat__row'>
                <LabeledDropdown label={text.direction} value={direction} onChange={value => setDirection(value === 'WTB' ? 'WTB' : 'WTS')}
                    options={[{ value: 'WTS', label: text.sell }, { value: 'WTB', label: text.buy }]} />
                <LabeledTextInput label={text.limit} value={limitText} help={text.limitHint} invalid={limit === undefined}
                    inputMode='numeric' maxLength={4} onChange={next => {
                        setLimitText(next);
                        const validLimit = chatLimit(next);
                        if (validLimit !== undefined) rememberChatLimit(validLimit);
                    }} />
            </div>
            <div className='trade-chat__stack'>
                <label htmlFor={stackId}>{text.stack}</label>
                <ComboBox id={stackId} filter='none' value={null} inputValue={stackQuery} onInputChange={query => {
                        setStackQuery(justPicked.current ? '' : query);
                        justPicked.current = false;
                    }}
                    options={choices.filter(choice => !selected.has(choice.key) && matchesStack(choice, stackQuery)).slice(0, maxStackOptions)
                        .map(choice => ({ key: choice.key, label: choice.label }))}
                    onChange={key => {
                        const choice = key === null ? undefined : byKey.get(key);
                        if (choice) {
                            setPicked(previous => [...previous, { key: choice.key, label: choice.label, price: '' }]);
                            justPicked.current = true;
                        }
                    }} />
            </div>
            {rows.map(row => <TradeChatPick key={row.key} row={row} age={age}
                onEdit={price => editPrice(row.key, price)} onRemove={() => removePick(row.key)} />)}
            <ChatLines rows={rows} direction={direction} limit={limit} />
        </QueryState>
    </section>;
};
