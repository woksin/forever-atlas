// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, TextField } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { PreviewProductionPlanParameters } from '../Previewing/Previewing';
import { SaveProductionPlan } from './Saving';
import { workshopText } from '../../workshopText';
import { stackedFormSx } from '../../../Design/responsive';

export const SavePlanForm = ({ request, fingerprint, disabled }: {
    request: PreviewProductionPlanParameters;
    fingerprint: string;
    disabled: boolean;
}) => {
    const { save: text } = useTranslation(workshopText);
    const [name, setName] = useState('');
    const [save] = SaveProductionPlan.use();
    const runner = useCommandRunner(text.failure);
    const navigate = useNavigate();
    const submit = async () => {
        if (disabled || runner.busy || !name.trim()) return;
        let planId: Guid | undefined;
        const saved = await runner.run(async () => {
            save.workspaceId = request.workspaceId;
            save.name = name.trim();
            save.recipeId = request.recipeId;
            save.quantity = request.quantity;
            save.marketKey = request.marketKey;
            save.crafterId = request.crafterId;
            save.fingerprint = fingerprint;
            const outcome = await save.execute();
            planId = outcome.response;
            return outcome;
        });
        if (saved) navigate(`${planId ? `/workshop/plans/${planId}` : '/workshop'}?workspace=${request.workspaceId}`);
    };

    return (
        <Box component='form' onSubmit={event => { event.preventDefault(); void submit(); }} sx={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 1, ...stackedFormSx }}>
            <TextField size='small' label={text.planName} value={name} onChange={event => setName(event.target.value)} slotProps={{ htmlInput: { maxLength: 120 } }} />
            <Button type='submit' variant='outlined' disabled={disabled || runner.busy || !name.trim()}>{text.submit}</Button>
            {runner.errors.length > 0 && <Alert severity='error'>{runner.errors.join(' ')}</Alert>}
        </Box>
    );
};
