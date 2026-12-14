// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

interface QuotedPrice {
    referenceCopper?: number | null;
    askCopper?: number | null;
    isFixture: boolean;
    factType: string;
    observedAt: Date | string;
}

export type PriceHeadline =
    | { kind: 'reference'; copper: number }
    | { kind: 'ask'; copper: number }
    | { kind: 'none' };

/** The market middle when the read model has one, otherwise the lowest listed price; never a computed guess. */
export const priceHeadline = (price: Pick<QuotedPrice, 'referenceCopper' | 'askCopper'>): PriceHeadline =>
    price.referenceCopper != null ? { kind: 'reference', copper: price.referenceCopper }
        : price.askCopper != null ? { kind: 'ask', copper: price.askCopper }
            : { kind: 'none' };

export type PriceBasis =
    | { kind: 'example' }
    | { kind: 'scan'; at: Date | string }
    | { kind: 'other'; at: Date | string };

/** Where the quote came from: an auction-house scan is an observed fact; any other source says so. */
export const priceBasis = (price: Pick<QuotedPrice, 'isFixture' | 'factType' | 'observedAt'>): PriceBasis =>
    price.isFixture || price.factType === 'fixture' ? { kind: 'example' }
        : price.factType === 'observed' ? { kind: 'scan', at: price.observedAt }
            : { kind: 'other', at: price.observedAt };
