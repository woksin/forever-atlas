// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { DefineMailRoutingRule } from './Defining';
import { applyRuleInput, useRuleFields } from '../MailRoutingRuleFields';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import type { CharacterNames } from '../../../Farming/useCharacterNames';
import { inventoryText } from '../../inventoryText';
import { stackedFormSx } from '../../../Design/responsive';

/** Adds one routing rule. */
export const DefineMailRoutingRuleForm = ({ workspaceId, characters }: { workspaceId: Guid; characters: CharacterNames }) => {
    const { form: text } = useTranslation(inventoryText).mail;
    const [define] = DefineMailRoutingRule.use();
    const runner = useCommandRunner();
    const { fields, input, clearItems } = useRuleFields(workspaceId, characters);

    const submit = async () => {
        if (!input) return;
        const done = await runner.run(() => {
            define.workspaceId = workspaceId as never;
            applyRuleInput(define as never, input);
            return define.execute();
        }, text.addFailed);
        if (done) clearItems();
    };

    return (
        <Box component='form' onSubmit={event => { event.preventDefault(); void submit(); }} sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Typography variant='subtitle2' component='h3'>{text.addTitle}</Typography>
            {fields}
            <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap', ...stackedFormSx }}>
                <Button type='submit' variant='contained' disabled={runner.busy || !input}>{text.addSubmit}</Button>
            </Box>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Box>
    );
};
