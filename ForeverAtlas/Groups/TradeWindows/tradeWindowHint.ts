import { defineTranslations } from '@cratis/arc/localization';
import type { AgendaTradeWindow } from '../../Agenda/GroupLoot/TradeWindows';
import { fillTemplate } from '../../Localization/fillTemplate.ts';

export const tradeWindowHintText = defineTranslations('en', {
    observed: 'Matching bag item: tradable to group for ~{remaining} (from bag read at {readAt})',
    unknown: 'Bag trade window: unknown',
    unavailable: 'Bag trade window unavailable',
}, {});

type Window = Pick<AgendaTradeWindow, 'readAt' | 'estimatedEndsAt'>;
type HintText = ReturnType<typeof tradeWindowHintText.forLocale>;

const formatRemaining = (seconds: number, locale?: string) => {
    const unit = (value: number, unit: string) => new Intl.NumberFormat(locale, { style: 'unit', unit, unitDisplay: 'narrow' }).format(value);
    const hours = Math.floor(seconds / 3600);
    const minutes = Math.floor(seconds / 60) % 60;
    if (!hours && !minutes) return unit(seconds, 'second');
    return [hours && unit(hours, 'hour'), minutes && unit(minutes, 'minute')].filter(Boolean).join(' ');
};

/** Show the soonest open window among matching bag slots, not proof about the specific pot item or award. */
export const formatTradeWindowHint = (windows: readonly Window[], now: Date, text: HintText, locale?: string) => {
    if (!windows.length) return text.unknown;
    const window = windows.reduce<Window | undefined>((earliest, candidate) => {
        const end = new Date(candidate.estimatedEndsAt);
        if (end <= now) return earliest;
        if (!earliest) return candidate;
        return end < new Date(earliest.estimatedEndsAt) ? candidate : earliest;
    }, undefined);
    if (!window) return undefined;

    const seconds = Math.ceil((new Date(window.estimatedEndsAt).getTime() - now.getTime()) / 1000);
    const readAt = new Intl.DateTimeFormat(locale, { hour: '2-digit', minute: '2-digit', hourCycle: 'h23' }).format(new Date(window.readAt));
    return fillTemplate(text.observed, { remaining: formatRemaining(seconds, locale), readAt });
};
