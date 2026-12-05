// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale } from '@cratis/arc.react';
import { Chip } from '@mui/material';
import { SectionCompleteness } from '../Accounts/Import/SectionCompleteness';
import { WithGlossary } from '../Glossary/GlossaryHint';
import { completenessLabel } from './format';
import { StateShape, useStateIcon } from './StateIcon';

export const CompletenessChip = ({ completeness }: { completeness: SectionCompleteness | undefined }) => {
    const locale = useLocale();
    const shape: StateShape = completeness === SectionCompleteness.complete ? 'good' : completeness === SectionCompleteness.partial ? 'partial' : 'neutral';
    const icon = useStateIcon(shape);
    const term = completeness === SectionCompleteness.complete ? 'complete' : completeness === SectionCompleteness.partial ? 'partial' : 'unknown';
    return (
        <WithGlossary term={term}>
        <Chip
            size='small'
            icon={icon}
            label={completenessLabel(completeness, locale?.locale)}
            color={completeness === SectionCompleteness.complete ? 'success' : completeness === SectionCompleteness.partial ? 'warning' : 'default'}
            variant={completeness === SectionCompleteness.complete || completeness === SectionCompleteness.partial ? 'filled' : 'outlined'}
        />
        </WithGlossary>
    );
};
