// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { AgendaTradeWindow } from './TradeWindows';
import type { AgendaItem } from '../../agendaItems';
import type { AgendaText } from '../../agendaText';
import { fillTemplate } from '../../../Localization/fillTemplate';

const duration = (seconds: number, locale: string) => {
    const unit = (value: number, name: string) => new Intl.NumberFormat(locale, { style: 'unit', unit: name, unitDisplay: 'long' }).format(value);
    const hours = Math.floor(seconds / 3600);
    const minutes = Math.floor(seconds / 60) % 60;
    if (hours || minutes) return [hours && unit(hours, 'hour'), minutes && unit(minutes, 'minute')].filter(Boolean).join(' ');
    return unit(seconds, 'second');
};

export const toTradeWindowItems = (windows: AgendaTradeWindow[], now: Date, text: AgendaText, locale = 'en'): AgendaItem[] =>
    windows.flatMap((window, index): AgendaItem[] => {
        const at = new Date(window.estimatedEndsAt);
        const readAt = new Date(window.readAt);
        const seconds = Math.ceil((at.getTime() - now.getTime()) / 1000);
        const age = Math.floor((now.getTime() - readAt.getTime()) / 1000);
        if (!(seconds > 0) || !(age >= 0)) return [];
        const characterId = window.characterId.toString();
        return [{
            key: `trade-window:${characterId}:${window.location}:${window.itemId}:${index}`,
            type: 'tradeWindow',
            characterId,
            title: fillTemplate(text.items.tradeWindowTitle, {
                item: window.itemName ?? fillTemplate(text.items.tradeWindowItemId, { id: window.itemId }),
                quantity: new Intl.NumberFormat(locale).format(window.quantity),
            }),
            detail: fillTemplate(text.items.tradeWindowDetail, { remaining: duration(seconds, locale), age: duration(age, locale) }),
            at,
            evidenceAt: readAt,
            state: 'upcoming',
        }];
    });
