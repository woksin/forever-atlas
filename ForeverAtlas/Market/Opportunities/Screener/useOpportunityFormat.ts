// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useMarketFormat } from '../../useMarketFormat';
import type { CandidateAsk, OpportunityCandidate } from '../Candidates/Candidates';
import { opportunitiesText } from '../opportunitiesText';

export const useOpportunityFormat = () => {
    const text = useTranslation(opportunitiesText);
    const market = useMarketFormat();
    const copper = (value?: string | null) => {
        if (value == null) return text.unknown;
        const safe = Number(value);
        return Number.isSafeInteger(safe) ? market.price(safe) : `${value}c`;
    };
    const ask = (value?: CandidateAsk | null) => value == null ? text.unknown : value.wholeUnitCopper != null ? copper(value.wholeUnitCopper) :
        market.format.fill(text.rational, { total: copper(value.totalCopper), units: market.quantity(value.units) });
    const itemLabel = (row: OpportunityCandidate) => row.itemName ?? (row.itemNumber != null
        ? market.format.fill(text.itemNumber, { id: row.itemNumber }) : row.itemId.toString());
    const label = (labels: Readonly<Record<string, string>>, name: string) => Object.prototype.hasOwnProperty.call(labels, name) ? labels[name] : text.unknown;
    return { copper, ask, itemLabel, label, format: market.format, percent: (value?: number | null) => value == null ? text.unknown : market.percent(value) };
};
