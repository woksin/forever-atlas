// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { SellAdvice } from '../Advisor/Advisor';
import { useSellLabels } from '../useSellLabels';
import { postingRuleText, scopeName } from './postingRuleText';
import '../Selling.css';

export const PostingRuleAdvice = ({ rule }: { rule: NonNullable<SellAdvice['posting']> }) => {
    const text = useTranslation(postingRuleText);
    const { format, copper } = useSellLabels();
    const scope = scopeName(rule.scope, text, format.fill);
    const reason = text.reasons[rule.reason as keyof typeof text.reasons];
    const band = rule.askBand && text.bands[rule.askBand as keyof typeof text.bands];
    const fees = rule.fees;
    return <>
        <p className='sell-text sell-strong'>{rule.unitCopper == null ? format.fill(text.hold, { scope }) :
            format.fill(text.post, { scope, price: copper(rule.unitCopper) })}</p>
        <p className='sell-text'>{reason}</p>
        <span className='sell-caption'>{format.fill(text.evidence, {
            candidate: copper(rule.candidateUnitCopper), floor: copper(rule.netFloorUnitCopper), net: rule.netStackCopper != null && rule.netStackCopper < 0 ? `−${copper(-rule.netStackCopper)}` : copper(rule.netStackCopper),
            source: text.floors[rule.floorSource as keyof typeof text.floors],
        })}</span>
        {band && <span className='sell-caption'>{format.fill(text.band, { band })}</span>}
        {fees && <span className='sell-caption'>{format.fill(text.feeEvidence, {
            source: fees.source === 'workspace-assumptions' ? text.assumptions : fees.source,
            cut: format.number(fees.cutBasisPoints / 100, 2), deposit: copper(fees.depositCopper),
        })}</span>}
        <span className='sell-caption'>{format.fill(text.plan, {
            stack: rule.stackSize, hours: rule.durationHours, cap: rule.postCap, keep: rule.keepQuantity,
        })}</span>
        {rule.suggestedQuantity > 0 && <span className='sell-caption'>
            {format.fill(text.quantity, { quantity: rule.suggestedQuantity })}
        </span>}
    </>;
};
