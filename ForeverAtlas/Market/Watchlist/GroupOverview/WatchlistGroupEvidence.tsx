import { useTranslation } from '@cratis/arc.react';
import { Stack, Typography } from '@mui/material';
import { useNow } from '../../../Agenda/useNow';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { groupsText } from '../Groups/groupsText';
import type { WatchlistGroupSummary } from './GroupOverview';

// Exact transport as decimal strings; never convert a copper amount to Number.
const price = (value: string, locale?: string) => {
    const copper = BigInt(value);
    return `${new Intl.NumberFormat(locale).format(copper / 10000n)}g ${(copper % 10000n) / 100n}s ${copper % 100n}c`;
};

export const WatchlistGroupEvidence = ({ group }: { group: WatchlistGroupSummary }) => {
    const text = useTranslation(groupsText);
    const format = useMessageFormat();
    const now = useNow();
    return <Stack spacing={0.5} aria-live='polite'>
        <Typography variant='body2'>{format.fill(text.selected, { count: group.watchedItems })} · {group.heldCount == null
            ? text.heldUnknown : format.fill(group.holdingsComplete ? text.held : text.heldPartial, { count: group.heldCount })}</Typography>
        {!group.asks.length && <Typography variant='body2' color='text.secondary'>{text.noAsk}</Typography>}
        {group.asks.map(ask => {
            const oldest = formatRelative(ask.oldestObservedAt, now, format.locale);
            const newest = formatRelative(ask.newestObservedAt, now, format.locale);
            return <div key={`${ask.providerId}:${ask.factType}:${ask.isFixture}`}>
                <Typography variant='body2'>{format.fill(text.ask, { low: price(ask.lowCopper, format.locale), high: price(ask.highCopper, format.locale),
                    count: ask.pricedItems, total: group.watchedItems })}</Typography>
                <Typography variant='body2' color='text.secondary' title={`${format.instant(ask.oldestObservedAt)} – ${format.instant(ask.newestObservedAt)}`}>
                    {format.fill(text.source, { provider: ask.providerId, evidence: ask.isFixture ? `${ask.factType} · ${text.fixture}` : ask.factType,
                        age: oldest === newest ? oldest : format.fill(text.ageRange, { oldest, newest }) })}
                </Typography>
            </div>;
        })}
    </Stack>;
};
