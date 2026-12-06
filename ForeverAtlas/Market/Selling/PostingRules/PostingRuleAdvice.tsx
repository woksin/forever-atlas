// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Typography } from '@mui/material';
import type { SellAdvice } from '../Advisor/Advisor';
import { useSellLabels } from '../useSellLabels';
import { postingRuleText, scopeName } from './postingRuleText';

export const PostingRuleAdvice = ({ rule }: { rule: NonNullable<SellAdvice['posting']> }) => {
    const text = useTranslation(postingRuleText);
    const { format, copper } = useSellLabels();
    const scope = scopeName(rule.scope, text, format.fill);
    const reason = text.reasons[rule.reason as keyof typeof text.reasons];
    const band = rule.askBand && text.bands[rule.askBand as keyof typeof text.bands];
    const fees = rule.fees;
    return <>
        <Typography variant='body2' fontWeight='bold'>{rule.unitCopper == null ? format.fill(text.hold, { scope }) :
            format.fill(text.post, { scope, price: copper(rule.unitCopper) })}</Typography>
        <Typography variant='body2'>{reason}</Typography>
        <Typography variant='caption' display='block'>{format.fill(text.evidence, {
            candidate: copper(rule.candidateUnitCopper), floor: copper(rule.netFloorUnitCopper), net: rule.netStackCopper != null && rule.netStackCopper < 0 ? `−${copper(-rule.netStackCopper)}` : copper(rule.netStackCopper),
            source: text.floors[rule.floorSource as keyof typeof text.floors],
        })}</Typography>
        {band && <Typography variant='caption' display='block'>{format.fill(text.band, { band })}</Typography>}
        {fees && <Typography variant='caption' display='block'>{format.fill(text.feeEvidence, {
            source: fees.source === 'workspace-assumptions' ? text.assumptions : fees.source,
            cut: format.number(fees.cutBasisPoints / 100, 2), deposit: copper(fees.depositCopper),
        })}</Typography>}
        <Typography variant='caption' display='block'>{format.fill(text.plan, {
            stack: rule.stackSize, hours: rule.durationHours, cap: rule.postCap, keep: rule.keepQuantity,
        })}</Typography>
        {rule.suggestedQuantity > 0 && <Typography variant='caption' display='block'>
            {format.fill(text.quantity, { quantity: rule.suggestedQuantity })}
        </Typography>}
    </>;
};
