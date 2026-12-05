// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useCallback, useMemo, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Chip, Paper, Typography } from '@mui/material';
import { formatCopper } from '../Design/format';
import { fillTemplate } from '../Localization/fillTemplate';
import { progressionText, ProgressionText } from './progressionText';

/** Enum labels are indexed by the numeric wire value, in the order the backend enums declare their members. */
export const gearRoles = ['Tank', 'Healer', 'Caster', 'Melee', 'Ranged', 'PvP'];
export const acquisitionKinds = ['Drop', 'Quest', 'Vendor', 'Reputation vendor', 'Recipe', 'Auction'];
export const evidenceLabels = ['Evidence unknown', 'Fixture', 'Community', 'Observed', 'Manual'];
export const confidences = ['Unknown', 'Low', 'Medium', 'High'];
export const bindRules = ['Bind rule unknown', 'Binds on pickup', 'Binds on equip', 'Not bound'];
export const upgradeBuckets = ['Unknown', 'Not an upgrade', 'Minor', 'Meaningful', 'Major'];
export const prerequisiteStates = ['Unknown', 'Met', 'Unmet'];
export const transferStates = ['Unknown', 'Not transferable', 'Possibly transferable'];
export const trainingKinds = ['Class spell', 'Weapon skill', 'Riding', 'Profession'];
export const trainingStates = ['Unknown', 'Available', 'Level too low', 'Skill too low'];
export const readinessStates = ['Unknown', 'Ready', 'Not ready', 'Open', 'Not required'];
export const prepCategories = ['Attunement', 'Gear', 'Enchant', 'Consumable', 'Resistance', 'Training', 'Other'];
export const contentTypes = ['Dungeon', 'Raid'];
export const resetRules = ['Reset unknown', 'No reset', 'Daily reset', 'Weekly reset'];
export const standings = ['Unknown', 'Hated', 'Hostile', 'Unfriendly', 'Neutral', 'Friendly', 'Honored', 'Revered', 'Exalted'];
export const attunementStates = ['Unknown', 'In progress', 'Complete'];
export const questEvidences = ['Unknown', 'Observed complete', 'In quest log', 'Observed not complete', 'Marked complete by you'];
export const levelingStyles = ['Fastest', 'Dungeon quests once', 'Zone completion', 'Attunements'];
export const cancelReasons = ['No longer planned', 'Completed', 'Created by mistake'];

/** The enum label lists for the active locale, in the same wire order as the arrays above. */
export const progressionLabels = (enums: ProgressionText['enums']) => ({
    gearRoles: Object.values(enums.gearRoles),
    acquisitionKinds: Object.values(enums.acquisitionKinds),
    evidenceLabels: Object.values(enums.evidenceLabels),
    confidences: Object.values(enums.confidences),
    bindRules: Object.values(enums.bindRules),
    upgradeBuckets: Object.values(enums.upgradeBuckets),
    prerequisiteStates: Object.values(enums.prerequisiteStates),
    transferStates: Object.values(enums.transferStates),
    trainingKinds: Object.values(enums.trainingKinds),
    trainingStates: Object.values(enums.trainingStates),
    readinessStates: Object.values(enums.readinessStates),
    prepCategories: Object.values(enums.prepCategories),
    contentTypes: Object.values(enums.contentTypes),
    resetRules: Object.values(enums.resetRules),
    standings: Object.values(enums.standings),
    attunementStates: Object.values(enums.attunementStates),
    questEvidences: Object.values(enums.questEvidences),
    levelingStyles: Object.values(enums.levelingStyles),
    cancelReasons: Object.values(enums.cancelReasons),
});

/** Localized enum label lists, indexed by the numeric wire value. */
export const useProgressionLabels = () => {
    const { enums } = useTranslation(progressionText);
    return useMemo(() => progressionLabels(enums), [enums]);
};

export const label = (labels: string[], value: unknown, unknown = 'Unknown'): string => labels[Number(value)] ?? unknown;

type ChipColor = 'default' | 'success' | 'warning' | 'error' | 'info';

/** Maps a tri-state (unknown / good / bad) numeric enum to a chip colour. */
export const stateColor = (value: unknown, good: number, bad: number): ChipColor =>
    Number(value) === good ? 'success' : Number(value) === bad ? 'error' : 'default';

export const copperOrUnknown = (copper: number | undefined | null, unknown = 'Unknown'): string =>
    copper === undefined || copper === null ? unknown : formatCopper(Number(copper));

export const minutesRange = (low: number | undefined | null, high: number | undefined | null, text?: ProgressionText['common']): string => {
    if (low == null && high == null) return text?.timeUnknown ?? 'Time unknown';
    if (low != null && high != null && low !== high) return text ? fillTemplate(text.minutesRange, { low, high }) : `${low}–${high} min (estimate)`;
    return text ? fillTemplate(text.minutesSingle, { minutes: low ?? high ?? 0 }) : `${low ?? high} min (estimate)`;
};

export const formatInstant = (value: Date | string, timeZone?: string | null, locale?: string): string => {
    const date = new Date(value);
    try {
        return new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'short', timeZone: timeZone ?? undefined, timeZoneName: 'short' }).format(date);
    } catch {
        return date.toISOString();
    }
};

export interface CatalogVersionLike {
    version: string;
    isFixture: boolean;
    note: string;
    gameBuild: unknown;
}

/** Says plainly when the catalog behind a screen is the synthetic fixture. */
export const CatalogNotice = ({ catalog }: { catalog?: CatalogVersionLike }) => {
    const { common } = useTranslation(progressionText);
    if (!catalog) return null;
    const values = { version: catalog.version, build: String(catalog.gameBuild), note: catalog.note };
    return catalog.isFixture
        ? <Alert severity='warning' variant='outlined'>{fillTemplate(common.fixtureCatalog, values)}</Alert>
        : <Typography variant='caption' color='text.secondary'>{fillTemplate(common.catalogVersion, values)}</Typography>;
};

export const DemoChip = ({ isDemo }: { isDemo?: boolean }) => {
    const { common } = useTranslation(progressionText);
    return isDemo ? <Chip size='small' color='warning' label={common.demoData} /> : null;
};

export const Notes = ({ title, items, severity = 'info' }: { title: string; items?: string[]; severity?: 'info' | 'warning' }) => {
    if (!items || items.length === 0) return null;
    return (
        <Alert severity={severity} variant='outlined'>
            <Typography variant='subtitle2' component='div'>{title}</Typography>
            <Box component='ul' sx={{ m: 0, pl: 2.5 }}>{items.map(item => <li key={item}><Typography variant='body2' component='span'>{item}</Typography></li>)}</Box>
        </Alert>
    );
};

export const Panel = ({ title, action, children }: { title: string; action?: ReactNode; children: ReactNode }) => (
    <Paper variant='outlined' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
            <Typography variant='h6' component='h2'>{title}</Typography>
            {action}
        </Box>
        {children}
    </Paper>
);

interface CommandOutcome {
    isSuccess: boolean;
    validationResults?: { message?: string }[];
    exceptionMessages?: string[];
}

/** Runs a command, keeps the refusal text for display and calls `after` when it was accepted. */
export const useRun = (after?: () => void) => {
    const { common } = useTranslation(progressionText);
    const [error, setError] = useState<string>();
    const [busy, setBusy] = useState(false);
    const run = useCallback(async (command: { execute: () => Promise<CommandOutcome> }) => {
        setBusy(true);
        setError(undefined);
        try {
            const result = await command.execute();
            if (result.isSuccess) {
                after?.();
                return true;
            }
            const messages = [...(result.validationResults ?? []).map(v => v.message), ...(result.exceptionMessages ?? [])].filter(Boolean);
            setError(messages.length > 0 ? messages.join(' ') : common.notAccepted);
        } catch {
            setError(common.sendFailed);
        } finally {
            setBusy(false);
        }
        return false;
    }, [after, common]);
    return { run, error, busy };
};

export const RunError = ({ error }: { error?: string }) => error ? <Alert severity='error'>{error}</Alert> : null;
