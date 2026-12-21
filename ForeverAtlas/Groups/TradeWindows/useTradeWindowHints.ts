import { useMemo } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { TradeWindowsInWorkspace, type AgendaTradeWindow } from '../../Agenda/GroupLoot/TradeWindows';
import { useNow } from '../../Agenda/useNow';
import { formatTradeWindowHint, tradeWindowHintText } from './tradeWindowHint';

const indexWindows = (rows: AgendaTradeWindow[]) => {
    const windows = new Map<number, AgendaTradeWindow[]>();
    for (const row of rows) {
        const sameItem = windows.get(row.itemId);
        if (sameItem) sameItem.push(row);
        else windows.set(row.itemId, [row]);
    }
    return windows;
};

export const useTradeWindowHints = (workspaceId: Guid, enabled: boolean) => {
    const [result] = TradeWindowsInWorkspace.when(enabled).use({ workspaceId, includeExpired: true });
    const byItem = useMemo(() => indexWindows(result.data), [result.data]);
    const now = useNow(1000);
    const text = useTranslation(tradeWindowHintText);
    const locale = useLocale()?.formatLocale;

    if (!enabled || !result.isReady) return () => undefined;
    if (!result.isSuccess || !result.isAuthorized) return () => text.unavailable;
    return (itemId: number) => formatTradeWindowHint(byItem.get(itemId) ?? [], now, text, locale);
};
