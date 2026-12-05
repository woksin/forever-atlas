// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, MenuItem, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { PlanDirectTransfer, PlanDirectTransferParameters } from './Plan';
import { InventoryOverview } from '../../Holdings/Search/Search';
import { observedLabel } from '../../../Design/Planning';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { inventoryText } from '../../inventoryText';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { stackedFormSx } from '../../../Design/responsive';

const TransferResult = ({ request, revision }: { request: PlanDirectTransferParameters; revision: string }) => {
    const { transfer: text } = useTranslation(inventoryText);
    const format = useMessageFormat();
    const [result, refresh] = PlanDirectTransfer.use(request);
    useRefreshOn(revision, () => { refresh(request); });
    const plan = result.data;
    return (
        <QueryState {...result}>
            {result.hasData && (plan.refusal ? <Alert severity='warning'>{plan.refusal}</Alert> : <>
                <Alert severity='warning'>{text.notConfirmed}</Alert>
                <Typography variant='body2'>{format.fill(text.reserveShort, { reserve: plan.reserve, shortage: plan.shortage, requested: request.quantity })}</Typography>
                {plan.recipientMailbox > 0 && <Typography variant='body2'>{format.fill(text.recipientMailbox, { count: plan.recipientMailbox })}</Typography>}
                {plan.sources.length === 0 && <Typography variant='body2'>{text.noSources}</Typography>}
                {plan.sources.map(source => <Typography key={`${source.characterId}:${source.location}`} variant='body2'>
                    {format.fill(text.source, { character: source.characterName, location: source.location, quantity: source.observedQuantity, knowledge: source.knowledge, observed: observedLabel(source.observedAt, format.locale) })}
                    {' '}{source.scopeBlockers || text.matchingScope}{source.knowledge !== 'known' ? text.excluded : ''}
                    {source.tentativeQuantity > 0 ? format.fill(text.check, { count: source.tentativeQuantity }) : ''}
                </Typography>)}
                {plan.omittedSources > 0 && <Typography variant='body2'>{format.fill(text.omitted, { omitted: plan.omittedSources, tentative: plan.omittedTentativeQuantity })}</Typography>}
            </>)}
        </QueryState>
    );
};

export const DirectTransferPlanner = ({ workspaceId, itemId, recipients, revision }: {
    workspaceId: Guid; itemId: number; recipients: InventoryOverview['locations']; revision: string;
}) => {
    const { transfer: text } = useTranslation(inventoryText);
    const [recipient, setRecipient] = useState('');
    const [quantity, setQuantity] = useState('1');
    const [request, setRequest] = useState<PlanDirectTransferParameters>();
    const target = recipients.find(row => row.characterId.toString() === recipient);
    const value = Number(quantity);
    const valid = Number.isInteger(value) && value >= 1 && value <= 10000;
    return <Box sx={{ display: 'grid', gap: 1 }}>
        <Typography variant='subtitle2'>{text.title}</Typography>
        <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', ...stackedFormSx }}>
            <TextField select size='small' label={text.recipient} value={target ? recipient : ''} sx={{ minWidth: { sm: 200 } }} onChange={event => { setRecipient(event.target.value); setRequest(undefined); }}>
                {recipients.map(row => <MenuItem key={row.characterId.toString()} value={row.characterId.toString()}>{row.characterName} · {row.characterId.toString().slice(0, 8)}</MenuItem>)}
            </TextField>
            <TextField size='small' label={text.quantity} type='number' helperText={text.quantityHelp} value={quantity} error={!valid} onChange={event => { setQuantity(event.target.value); setRequest(undefined); }} />
            <Button disabled={!target || !valid} onClick={() => target && setRequest({ workspaceId, itemId, recipientId: target.characterId, quantity: value })}>{text.plan}</Button>
        </Box>
        {request && target && <TransferResult request={request} revision={revision} />}
    </Box>;
};
