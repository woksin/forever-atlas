// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Box, Button, Paper, Typography } from '@mui/material';
import { designText } from './designText';
import { CoverageReason, DataSection, FixKind, fixFor } from './coverageReasons';

/** Why a screen is empty; each reason has a default explanation and one default action. */
export type EmptyReason = 'noImport' | 'filtered' | 'needsSetting' | 'needsAddon' | 'demo' | 'stale' | 'addonMissing';

/** How each screen-level reason reads in the central coverage lookup. */
export const coverageReasonOf: Record<EmptyReason, CoverageReason> = {
    noImport: 'noImport', filtered: 'filtered', needsSetting: 'sourceDisabled', needsAddon: 'neverCaptured',
    demo: 'demoMode', stale: 'stale', addonMissing: 'addonSectionMissing',
};

export interface EmptyAction {
    label: string;
    /** Route to open. */
    to?: string;
    /** Handler, for actions such as clearing a filter. */
    onClick?: () => void;
}

export interface EmptyStateProps {
    reason: EmptyReason;
    /** The data section the screen shows; the central lookup picks the "fix this" action from reason and section. */
    section?: DataSection;
    /** Screen-specific explanation; replaces the default sentence for the reason. */
    message?: ReactNode;
    /** Replaces the default action for the reason. */
    action?: EmptyAction;
    /** Extra action rendered next to the main one, e.g. loading demo data. */
    secondary?: ReactNode;
}

/** Says why a screen is empty and offers one action to change that. */
export const EmptyState = ({ reason, section, message, action, secondary }: EmptyStateProps) => {
    const { emptyState } = useTranslation(designText);
    const labels: Record<EmptyReason, { text: string; action: string }> = {
        noImport: { text: emptyState.noImport, action: emptyState.noImportAction },
        filtered: { text: emptyState.filtered, action: emptyState.filteredAction },
        needsSetting: { text: emptyState.needsSetting, action: emptyState.needsSettingAction },
        needsAddon: { text: emptyState.needsAddon, action: emptyState.needsAddonAction },
        demo: { text: emptyState.demo, action: emptyState.demoAction },
        stale: { text: emptyState.stale, action: emptyState.dataQualityAction },
        addonMissing: { text: emptyState.addonMissing, action: emptyState.needsAddonAction },
    };
    const fixLabels: Record<FixKind, string> = {
        import: reason === 'demo' ? emptyState.demoAction : emptyState.noImportAction,
        step: emptyState.fixStepAction,
        dataQuality: emptyState.dataQualityAction,
        coverage: emptyState.needsAddonAction,
        settings: emptyState.needsSettingAction,
        clearFilter: emptyState.filteredAction,
    };
    const fix = fixFor(coverageReasonOf[reason], section);
    const chosen = action ?? { label: section ? fixLabels[fix.kind] : labels[reason].action, to: fix.to };
    return (
        <Paper variant='outlined' role='status' sx={{ p: { xs: 2, sm: 3 } }}>
            <Typography color='text.secondary' sx={{ mb: 2 }}>{message ?? labels[reason].text}</Typography>
            <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap', '& > *': { flex: { xs: '1 1 100%', sm: '0 0 auto' } } }}>
                {chosen.to
                    ? <Button variant='contained' component={RouterLink} to={chosen.to}>{chosen.label}</Button>
                    : <Button variant='contained' onClick={chosen.onClick}>{chosen.label}</Button>}
                {secondary}
            </Box>
        </Paper>
    );
};
