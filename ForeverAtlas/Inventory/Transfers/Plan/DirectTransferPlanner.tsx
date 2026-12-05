// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, MenuItem, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { PlanDirectTransfer, PlanDirectTransferParameters } from './Plan';
import { InventoryOverview } from '../../Holdings/Search/Search';
import { observedLabel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';

const TransferResult = ({ request, revision }: { request: PlanDirectTransferParameters; revision: string }) => {
    const [result, refresh] = PlanDirectTransfer.use(request);
    useRefreshOn(revision, () => { refresh(request); });
    const plan = result.data;
    return (
        <QueryState {...result}>
            {result.hasData && (plan.refusal ? <Alert severity='warning'>{plan.refusal}</Alert> : <>
                <Alert severity='warning'>No transfer is confirmed. Bind status of each copy and permission to mail or trade with the recipient are unobserved. Verify both in game. Nothing will be sent.</Alert>
                <Typography variant='body2'>Reserve target: {plan.reserve}. Short by {plan.shortage} of {request.quantity} requested, counting only fresh, matching bag and bank stock on other characters after reserve. Unknown or partial locations may hold more.</Typography>
                {plan.recipientMailbox > 0 && <Typography variant='body2'>{plan.recipientMailbox} already in the recipient's mailbox (snapshot). Collect them in game; they are not subtracted from the copies requested.</Typography>}
                {plan.sources.length === 0 && <Typography variant='body2'>No bag or bank copies observed on other characters.</Typography>}
                {plan.sources.map(source => <Typography key={`${source.characterId}:${source.location}`} variant='body2'>
                    {source.characterName} · {source.location}: {source.observedQuantity} observed ({source.knowledge}, {observedLabel(source.observedAt)}).
                    {' '}{source.scopeBlockers || 'Matching observed scope.'}{source.knowledge !== 'known' ? ' Excluded until refreshed.' : ''}
                    {source.tentativeQuantity > 0 ? ` Check ${source.tentativeQuantity} here before moving by hand.` : ''}
                </Typography>)}
                {plan.omittedSources > 0 && <Typography variant='body2'>First 50 sources shown. {plan.omittedSources} additional locations not listed account for {plan.omittedTentativeQuantity} tentative copies.</Typography>}
            </>)}
        </QueryState>
    );
};

export const DirectTransferPlanner = ({ workspaceId, itemId, recipients, revision }: {
    workspaceId: Guid; itemId: number; recipients: InventoryOverview['locations']; revision: string;
}) => {
    const [recipient, setRecipient] = useState('');
    const [quantity, setQuantity] = useState('1');
    const [request, setRequest] = useState<PlanDirectTransferParameters>();
    const target = recipients.find(row => row.characterId.toString() === recipient);
    const value = Number(quantity);
    const valid = Number.isInteger(value) && value >= 1 && value <= 10000;
    return <Box sx={{ display: 'grid', gap: 1 }}>
        <Typography variant='subtitle2'>Plan a direct transfer</Typography>
        <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
            <TextField select size='small' label='Recipient' value={target ? recipient : ''} sx={{ minWidth: 200 }} onChange={event => { setRecipient(event.target.value); setRequest(undefined); }}>
                {recipients.map(row => <MenuItem key={row.characterId.toString()} value={row.characterId.toString()}>{row.characterName} · {row.characterId.toString().slice(0, 8)}</MenuItem>)}
            </TextField>
            <TextField size='small' label='Quantity to move' type='number' helperText='1 to 10,000 additional copies' value={quantity} error={!valid} onChange={event => { setQuantity(event.target.value); setRequest(undefined); }} />
            <Button disabled={!target || !valid} onClick={() => target && setRequest({ workspaceId, itemId, recipientId: target.characterId, quantity: value })}>Plan transfer</Button>
        </Box>
        {request && target && <TransferResult request={request} revision={revision} />}
    </Box>;
};
