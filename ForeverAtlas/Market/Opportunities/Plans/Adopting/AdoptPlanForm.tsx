// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Alert, Button, Stack, TextField } from '@mui/material';
import { useState } from 'react';
import { useCommandRunner } from '../../../../Farming/useCommandRunner';
import type { OpportunityCandidate } from '../../Candidates/Candidates';
import { opportunitiesText } from '../../opportunitiesText';
import { AdoptOpportunityPlan } from './Adopting';

export const AdoptPlanForm = ({ row }: { row: OpportunityCandidate }) => {
    const { plans } = useTranslation(opportunitiesText);
    const [quantity, setQuantity] = useState('');
    const [budget, setBudget] = useState('');
    const [adopt] = AdoptOpportunityPlan.use();
    const [submitted, setSubmitted] = useState(false);
    const { busy, error, run } = useCommandRunner();
    const invalid = !/^\d{0,7}$/.test(quantity) || Number(quantity) > 1_000_000 || !/^\d{0,13}$/.test(budget);

    const submit = async () => {
        const entered = Number(quantity);
        const itemClaims = row.itemNumber != null && entered > 0 ? [{ itemId: row.itemNumber, quantity: entered }] : [];
        setSubmitted(await run(() => {
            adopt.workspaceId = row.workspaceId;
            adopt.marketKey = row.marketKey;
            adopt.candidateKey = row.id;
            adopt.expectedVersion = row.version;
            adopt.itemClaims = itemClaims;
            adopt.goldBudgetCopper = Number(budget);
            return adopt.execute();
        }, plans.failed));
    };

    return <Stack gap={1}>
        {error && <Alert severity='warning'>{error}</Alert>}
        <Stack direction={{ xs: 'column', sm: 'row' }} gap={1}>
            {row.itemNumber != null && <TextField size='small' type='number' label={plans.quantity} value={quantity} disabled={busy || submitted}
                onChange={event => setQuantity(event.target.value)} />}
            <TextField size='small' type='number' label={plans.budget} value={budget} disabled={busy || submitted}
                onChange={event => setBudget(event.target.value)} />
            <Button variant='outlined' disabled={invalid || busy || submitted} onClick={() => void submit()}>{plans.adopt}</Button>
        </Stack>
    </Stack>;
};
