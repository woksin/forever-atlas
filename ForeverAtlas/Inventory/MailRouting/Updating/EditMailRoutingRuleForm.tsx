// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Button, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { UpdateMailRoutingRule } from './Updating';
import { applyRuleInput, type RuleInput, useRuleFields } from '../MailRoutingRuleFields';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import type { CharacterNames } from '../../../Farming/useCharacterNames';

export interface EditMailRoutingRuleFormProps {
    workspaceId: Guid;
    ruleId: Guid;
    /** The rule as it is stored now. Read once, when the form opens. */
    rule: RuleInput;
    characters: CharacterNames;
    onClose: () => void;
}

/** Changes one routing rule in place. The rule keeps its position among rules of the same priority. */
export const EditMailRoutingRuleForm = ({ workspaceId, ruleId, rule, characters, onClose }: EditMailRoutingRuleFormProps) => {
    const [update] = UpdateMailRoutingRule.use();
    const runner = useCommandRunner();
    const { fields, input } = useRuleFields(workspaceId, characters, rule);

    const submit = async () => {
        if (!input) return;
        const done = await runner.run(() => {
            update.ruleId = ruleId as never;
            applyRuleInput(update as never, input);
            return update.execute();
        }, 'The routing rule could not be changed.');
        if (done) onClose();
    };

    return (
        <Box component='form' onSubmit={event => { event.preventDefault(); void submit(); }} sx={{ display: 'flex', flexDirection: 'column', gap: 1.5, py: 1 }}>
            <Typography variant='subtitle2' component='h3'>Edit routing rule</Typography>
            {fields}
            <Box sx={{ display: 'flex', gap: 1.5 }}>
                <Button type='submit' variant='contained' disabled={runner.busy || !input}>Save changes</Button>
                <Button color='inherit' disabled={runner.busy} onClick={onClose}>Cancel</Button>
            </Box>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Box>
    );
};
