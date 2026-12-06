import { useState } from 'react';
import { Button, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { itemName, type ItemNames } from '../../ItemCatalog/Listing/ItemLabel';
import { ReplacementAsksForCharacter } from './Asks/Asks';
import type { ConsumableNeedRow } from './needContract';
import { substitutionsText } from './substitutionsText';

export type ReplacementChoices = Readonly<Record<string, number>>;
export type Replacement = { itemId: number; quantity: number };

export const needKey = (need: ConsumableNeedRow): string =>
    JSON.stringify([need.group.id.toString(), need.group.itemIds, need.target, need.shortfall]);

export const confirmedReplacement = (need: ConsumableNeedRow, choices: ReplacementChoices): Replacement | undefined => {
    const itemId = choices[needKey(need)];
    const quantity = need.shortfall;
    return itemId && quantity && quantity > 0 && need.group.itemIds.includes(itemId) ? { itemId, quantity } : undefined;
};

const NeedChoice = ({ items, nameOf, suggested, confirmed, quantity, onChange }: {
    items: readonly number[]; nameOf: (id: number) => string; suggested?: number;
    confirmed?: number; quantity: number; onChange: (item?: number) => void;
}) => {
    const text = useTranslation(substitutionsText);
    const format = useMessageFormat();
    const [draft, setDraft] = useState<number>();
    const selected = draft && items.includes(draft) ? draft : suggested && items.includes(suggested) ? suggested : items[0];
    if (confirmed && items.includes(confirmed)) return <Stack direction='row' useFlexGap flexWrap='wrap' alignItems='center'>
        <Typography role='status'>{format.fill(text.confirmed, { item: nameOf(confirmed), count: quantity })}</Typography>
        <Button size='small' onClick={() => onChange()}>{text.clear}</Button>
    </Stack>;
    if (items.length === 0) return <Typography variant='body2'>{text.noVendor}</Typography>;
    return <Stack direction='row' useFlexGap flexWrap='wrap' alignItems='center' spacing={1}>
        <TextField select size='small' label={text.choose} value={selected ?? ''} onChange={event => setDraft(Number(event.target.value))}>
            {items.map(item => <MenuItem value={item} key={item}>{nameOf(item)}</MenuItem>)}
        </TextField>
        <Button size='small' variant='outlined' onClick={() => onChange(selected)}>{text.confirm}</Button>
    </Stack>;
};

export const SubstitutionNeeds = ({ workspaceId, characterId, needs, names, choices, onChoice, routable }: {
    workspaceId: Guid; characterId: Guid; needs: readonly ConsumableNeedRow[]; names?: ItemNames;
    choices: ReplacementChoices; onChoice: (key: string, item?: number) => void;
    routable?: ReadonlyMap<string, readonly number[]>;
}) => {
    const text = useTranslation(substitutionsText);
    const format = useMessageFormat();
    const [result] = ReplacementAsksForCharacter.when(needs.length > 0).use(needs.length > 0 ? { workspaceId, characterId } : undefined);
    const asks = result.isSuccess && result.isAuthorized ? result.data ?? [] : [];
    if (needs.length === 0) return null;
    const now = new Date();
    const nameOf = (id: number) => itemName(id, names, `#${id}`);
    return <Stack spacing={1}>
        <Typography variant='body2' color='text.secondary'>{text.planningOnly}</Typography>
        {needs.map(need => {
            const key = needKey(need);
            // The query orders fresh, real asks by exact copper then newest evidence.
            const ask = asks.find(ask => need.group.itemIds.includes(ask.itemId));
            const stock = need.members.map(member => format.fill(text.stockMember,
                { item: nameOf(member.itemId), count: member.observedQuantity ?? text.unknown })).join(' · ');
            return <Paper key={key} variant='outlined' sx={{ p: 1.5 }}>
                <Stack spacing={0.5}>
                    <Typography variant='subtitle1'>{need.group.name}</Typography>
                    <Typography>{format.fill(text.stock, { target: need.target, stock: need.observedQuantity ?? text.unknown, shortfall: need.shortfall ?? text.unknown })}</Typography>
                    <Typography variant='body2'>{stock}</Typography>
                    {need.freshUsableQuantity != null && <Typography variant='body2'>{format.fill(text.freshUsable, { count: need.freshUsableQuantity })}</Typography>}
                    {need.stockObservedAt && <Typography variant='body2' color='text.secondary'>{format.fill(text.stockAge, { when: formatRelative(need.stockObservedAt, now, format.locale) })}{need.stockIsStale && ` · ${text.staleStock}`}</Typography>}
                    <Typography variant='body2'>{ask ? format.fill(text.ask, { item: nameOf(ask.itemId), copper: ask.copper,
                        source: ask.source, market: ask.market, when: formatRelative(ask.observedAt, now, format.locale) }) : text.askUnknown}</Typography>
                    {need.shortfall != null && need.shortfall > 0 && <NeedChoice items={routable ? routable.get(key) ?? [] : need.group.itemIds}
                        nameOf={nameOf} quantity={need.shortfall} suggested={ask?.itemId} confirmed={choices[key]} onChange={item => onChoice(key, item)} />}
                </Stack>
            </Paper>;
        })}
    </Stack>;
};
