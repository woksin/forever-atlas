// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience } from '../../../Exporting/ExportNotice';
import type { ReactNode } from 'react';
import { usePriceHistoryText } from '../../../Economy/Pricing/PriceHistoryLabel';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Box, Chip, Paper, Stack, Typography } from '@mui/material';
import { PrintActions } from '../../../Design/PrintActions';
import { QueryState } from '../../../Design/QueryState';
import { formatRelative } from '../../../Design/format';
import { itemName, useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { MarketSelector } from '../../../Market/MarketSelector';
import { PricesInMarket, type ItemPrice } from '../../../Market/Prices/Current/Current';
import { useMarketFormat } from '../../../Market/useMarketFormat';
import { useSelectedMarket } from '../../../Market/useSelectedMarket';
import { useWantedItems } from '../../../Market/Watchlist/ListingWantedItems/useWantedItems';
import { prepWindowText } from '../prepWindowText';
import type { PrepWindow } from './Listing';
import { prepDueAt } from './usePrepWindows';

interface Props {
    workspaceId: Guid;
    windows: readonly PrepWindow[];
    now: Date;
    controls?: (window: PrepWindow) => ReactNode;
}

interface Ask {
    copper: number;
    observedAt: Date;
}

// Use the most recent observation for ties.
const preferAsk = (next: Ask, current: Ask, direction: 1 | -1) => next.copper === current.copper
    ? next.observedAt > current.observedAt
    : (next.copper - current.copper) * direction < 0;

// Unobserved asks do not count as zero.
const observedRange = (price: ItemPrice | undefined) => {
    let latest: Ask | undefined;
    let low: Ask | undefined;
    let high: Ask | undefined;
    for (const point of price?.window ?? []) {
        if (point.askCopper == null || point.askCopper <= 0) continue;
        const ask = { copper: point.askCopper, observedAt: new Date(point.observedAt) };
        if (!latest || ask.observedAt > latest.observedAt) latest = ask;
        if (point.isInferred) continue;
        if (!low || preferAsk(ask, low, 1)) low = ask;
        if (!high || preferAsk(ask, high, -1)) high = ask;
    }
    return { low, high, latest };
};

const useBuyList = (workspaceId: Guid, now: Date, marketKey?: string) => {
    const text = useTranslation(prepWindowText);
    const { format, price } = useMarketFormat();
    const depthText = usePriceHistoryText();
    const names = useItemNames(workspaceId);
    const wanted = useWantedItems(workspaceId);
    const [prices] = PricesInMarket.when(!!marketKey).use(marketKey ? { marketKey } : undefined);
    const byId = new Map(prices.data.filter(row => row.marketKey === marketKey && !row.isFixture).map(row => [row.itemId, row]));
    const age = (ask: Ask) => formatRelative(ask.observedAt, now, format.locale);
    const ready = wanted.result.isSuccess && wanted.result.isAuthorized && (!marketKey || prices.isSuccess && prices.isAuthorized);

    const line = (itemId: number) => {
        const item = itemName(itemId, names);
        const owners = wanted.rows.filter(row => row.wanted.itemId === itemId);
        if (!owners.length) return format.fill(text.unlisted, { item });
        const active = owners.filter(row => row.ownerIsActive);
        if (!active.length) return format.fill(text.ownedInactive, { item });
        const open = active.filter(row => !row.heldObserved);
        if (!open.length) return format.fill(text.alreadyHeld, { item });
        if (marketKey && !open.some(row => row.ownerMarket === marketKey)) return format.fill(text.otherMarket, { item });
        const current = byId.get(itemId);
        if (!current) return format.fill(text.unknownPrice, { item });
        const depth = current.askHistoryDepth;
        const { low, high, latest } = observedRange(current);
        const amount = !latest ? format.fill(text.unknownPrice, { item }) : depth?.isWarmingUp !== false || !low || !high || low.copper === high.copper
            ? format.fill(text.singleAsk, { item, price: price(latest.copper), age: age(latest) })
            : format.fill(text.range, { item, low: price(low.copper), high: price(high.copper), lowAge: age(low), highAge: age(high) });
        return depth ? `${amount} · ${depthText.label(depth)}` : amount;
    };

    return { ready, line, wanted: wanted.result, prices };
};

type BuyList = ReturnType<typeof useBuyList>;

interface BuyListLinesProps {
    itemIds: readonly number[];
    lines: readonly string[];
    list: BuyList;
    scope: string;
    hasMarket: boolean;
}

const BuyListLines = ({ itemIds, lines, list, scope, hasMarket }: BuyListLinesProps) => {
    const text = useTranslation(prepWindowText);
    if (!itemIds.length) return <Typography variant='body2'>{text.noItems}</Typography>;
    const items = <Box component='ul' sx={{ my: 0, pl: 3 }}>
        {lines.map((line, index) => <Typography component='li' variant='body2' key={itemIds[index]}>{line}</Typography>)}
    </Box>;
    return <>
        <Typography variant='caption' color='text.secondary'>{scope}</Typography>
        <QueryState {...list.wanted}>{hasMarket ? <QueryState {...list.prices}>{items}</QueryState> : items}</QueryState>
    </>;
};

interface CardProps {
    window: PrepWindow;
    now: Date;
    list: BuyList;
    scope: string;
    hasMarket: boolean;
    controls?: Props['controls'];
}

const PrepWindowCard = ({ window, now, list, scope, hasMarket, controls }: CardProps) => {
    const text = useTranslation(prepWindowText);
    const { format } = useMarketFormat();
    const { title, startsAt, endsAt, place, playerNote, itemIds, calendar } = window.details;
    const dates = format.fill(text.dates, { start: format.instant(startsAt), end: format.instant(endsAt) });
    const source = calendar ? format.fill(text.sighting, { event: calendar.title }) : text.manual;
    const placeLine = format.fill(text.place, { place });
    const noteLine = playerNote ? format.fill(text.playerNote, { note: playerNote }) : '';
    const due = prepDueAt(window);
    const reminder = format.fill(due <= now.getTime() ? text.reminderDue : text.reminderAt, { date: format.instant(new Date(due)) });
    const open = new Date(startsAt) <= now ? text.active : '';
    const copyReady = !itemIds.length || list.ready;
    const lines = list.ready ? itemIds.map(list.line) : [];
    const items = itemIds.length ? [scope, ...lines] : [text.noItems];
    const copied = [title, dates, open, source, placeLine, noteLine, reminder, text.list, ...items].filter(Boolean).join('\n');

    return <Paper variant='outlined' sx={{ p: 1.5, overflowWrap: 'anywhere' }}>
        <Stack spacing={0.75}>
            <Stack direction='row' gap={1} flexWrap='wrap' alignItems='center'>
                <Typography component='h3' variant='h6'>{title}</Typography>
                {open && <Chip size='small' label={open} />}
            </Stack>
            <Typography>{dates}</Typography>
            <Typography variant='body2' color='text.secondary'>{source}</Typography>
            <Typography variant='body2'>{placeLine}</Typography>
            {noteLine && <Typography variant='body2'>{noteLine}</Typography>}
            <Typography variant='body2'>{reminder}</Typography>
            <Typography component='h4' variant='subtitle2'>{text.list}</Typography>
            <BuyListLines itemIds={itemIds} lines={lines} list={list} scope={scope} hasMarket={hasMarket} />
            {copyReady && <PrintActions audience={ExportAudience.Private} text={copied} print={!!controls} />}
            {controls?.(window)}
        </Stack>
    </Paper>;
};

export const PrepWindowCards = ({ workspaceId, windows, now, controls }: Props) => {
    const text = useTranslation(prepWindowText);
    const { format } = useMarketFormat();
    const { markets, selected, select } = useSelectedMarket();
    const realMarkets = markets.filter(market => !market.isFixture);
    const market = realMarkets.find(option => option.key === selected?.key) ?? realMarkets[0];
    const list = useBuyList(workspaceId, now, windows.some(window => window.details.itemIds.length > 0) ? market?.key : undefined);
    const scope = market ? format.fill(text.market, { market: market.label }) : text.noMarket;

    return <Stack spacing={1}>
        {controls && realMarkets.length > 1 && <Box className='atlas-no-print'>
            <MarketSelector markets={realMarkets} selected={market} onSelect={select} />
        </Box>}
        {windows.map(window => <PrepWindowCard key={String(window.id)} window={window} now={now}
            list={list} scope={scope} hasMarket={!!market} controls={controls} />)}
    </Stack>;
};
