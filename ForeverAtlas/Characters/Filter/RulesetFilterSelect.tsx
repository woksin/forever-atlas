// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { MenuItem, TextField } from '@mui/material';
import { onboardingText } from '../../Onboarding/onboardingText';
import { charactersText } from '../charactersText';

export const RulesetFilterSelect = ({ ruleset, set }: { ruleset?: string; set: (ruleset?: string) => void }) => {
    const { mapping: text } = useTranslation(onboardingText);
    const { filter } = useTranslation(charactersText);
    return (
        <TextField select size='small' label={text.ruleset} value={ruleset ?? ''} onChange={event => set(event.target.value || undefined)} sx={{ minWidth: 200, width: { xs: '100%', sm: 'auto' } }}>
            <MenuItem value=''>{filter.allRulesets}</MenuItem>
            {Object.entries(text.rulesetLabels).map(([key, label]) => <MenuItem key={key} value={key}>{label}</MenuItem>)}
        </TextField>
    );
};
