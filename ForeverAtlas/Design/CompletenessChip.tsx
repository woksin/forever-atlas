// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Chip } from '@mui/material';
import { SectionCompleteness } from '../Accounts/Import/SectionCompleteness';
import { completenessLabel } from './format';

export const CompletenessChip = ({ completeness }: { completeness: SectionCompleteness | undefined }) => (
    <Chip
        size='small'
        label={completenessLabel(completeness)}
        color={completeness === SectionCompleteness.complete ? 'success' : completeness === SectionCompleteness.partial ? 'warning' : 'default'}
        variant={completeness === SectionCompleteness.complete || completeness === SectionCompleteness.partial ? 'filled' : 'outlined'}
    />
);
