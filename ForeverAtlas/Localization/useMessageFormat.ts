// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Fragment, ReactNode, createElement } from 'react';
import { useLocale } from '@cratis/arc.react';

type MessageValues = Record<string, string | number>;

/** Presentation helpers for module catalogs: named placeholders, plain counts and local dates in the active locale. */
export const useMessageFormat = () => {
    const locale = useLocale()?.formatLocale;
    const whole = (value: number): string => new Intl.NumberFormat(locale, { useGrouping: false }).format(value);
    return {
        locale,
        /** A whole or decimal number without grouping, matching the compact English display. */
        number: (value: number, fractionDigits?: number): string => new Intl.NumberFormat(locale, {
            useGrouping: false,
            ...(fractionDigits === undefined ? {} : { minimumFractionDigits: fractionDigits, maximumFractionDigits: fractionDigits }),
        }).format(value),
        /** A local date and time for display only; stored timestamps are untouched. */
        dateTime: (value: Date | string): string => new Date(value).toLocaleString(locale),
        /** A medium date with a short time, as the journals show instants. */
        instant: (value: Date | string): string => new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value)),
        /** A local time of day. */
        time: (value: Date | string): string => new Date(value).toLocaleTimeString(locale),
        /** Replaces `{name}` placeholders; numbers are formatted for the locale and values stay plain text. */
        fill: (template: string, values: MessageValues): string => template.replace(/\{(\w+)\}/g, (match, name: string) => {
            const value = values[name];
            return value === undefined ? match : typeof value === 'number' ? whole(value) : value;
        }),
        /** Like `fill`, for placeholders that stand for components; the template decides the word order. */
        parts: (template: string, values: Record<string, ReactNode>): ReactNode[] => template.split(/(\{\w+\})/).map((piece, index) => {
            const name = /^\{(\w+)\}$/.exec(piece)?.[1];
            return name !== undefined && name in values ? createElement(Fragment, { key: index }, values[name]) : piece;
        }),
    };
};
