// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { Box, Chip, Typography } from '@mui/material';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { formatRate, formatSignedCopper } from '../../../Farming/money';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { goalsText } from '../../goalsText';
import { FeasibilityOfGoldGoals, GoldGoalFeasibility } from './Feasibility';
import { GoldFeasibilityVerdict } from './GoldFeasibilityVerdict';
import { formatRange } from '../../../Design/evidence';

const verdictKeys: Record<GoldFeasibilityVerdict, 'unknown' | 'onPace' | 'borderline' | 'short'> = {
    [GoldFeasibilityVerdict.unknown]: 'unknown',
    [GoldFeasibilityVerdict.onPace]: 'onPace',
    [GoldFeasibilityVerdict.borderline]: 'borderline',
    [GoldFeasibilityVerdict.short]: 'short',
};

const verdictColors: Record<GoldFeasibilityVerdict, 'default' | 'success' | 'warning'> = {
    [GoldFeasibilityVerdict.unknown]: 'default',
    [GoldFeasibilityVerdict.onPace]: 'success',
    [GoldFeasibilityVerdict.borderline]: 'warning',
    [GoldFeasibilityVerdict.short]: 'warning',
};

const known = <T,>(value: T | null | undefined): value is T => value !== undefined && value !== null;

/**
 * Deadline feasibility of the workspace's gold goals by gold goal id. The query is computed on read, so it is
 * asked again whenever the signature of what the caller already shows changes.
 */
export const useGoldFeasibility = (workspaceId: string, signature: string): ReadonlyMap<string, GoldGoalFeasibility> => {
    const request = { workspaceId: Guid.parse(workspaceId) };
    const [result, refresh] = FeasibilityOfGoldGoals.use(request);
    useRefreshOn(signature, () => { refresh(request); });
    const rows = result.data;
    return useMemo(() => new Map((rows ?? []).map(row => [row.goalId.toString(), row])), [rows]);
};

const useFeasibilityLines = () => {
    const { feasibility: text } = useTranslation(goalsText);
    const format = useMessageFormat();
    const locale = format.locale;
    const copper = (value: number) => formatSignedCopper(value, false, locale);
    const range = (low: number, high: number, one: (value: number) => string) =>
        formatRange(one(low), one(high), locale);

    const verdict = (row: GoldGoalFeasibility): string => {
        if (!known(row.requiredCopperPerDay)) return text.verdictUnknownGold;
        const pace = row.ledgerPace;
        const required = copper(row.requiredCopperPerDay);
        if (!known(pace.lowCopperPerDay) || !known(pace.highCopperPerDay)) {
            return format.fill(text.verdictUnknownPace, {
                required, days: row.daysLeft, flows: pace.cashFlows, history: pace.historyDays, minFlows: pace.minimumCashFlows, minDays: pace.minimumHistoryDays,
            });
        }
        const values = {
            required,
            days: row.daysLeft,
            pace: range(pace.lowCopperPerDay, pace.highCopperPerDay, value => formatSignedCopper(value, true, locale)),
            gap: known(row.shortfallLowCopperPerDay) && known(row.shortfallHighCopperPerDay)
                ? range(row.shortfallLowCopperPerDay, row.shortfallHighCopperPerDay, copper)
                : '',
            gapHigh: known(row.shortfallHighCopperPerDay) ? copper(row.shortfallHighCopperPerDay) : '',
        };
        switch (row.verdict) {
            case GoldFeasibilityVerdict.onPace: return format.fill(text.verdictOnPace, values);
            case GoldFeasibilityVerdict.borderline: return format.fill(text.verdictBorderline, values);
            default: return format.fill(text.verdictShort, values);
        }
    };

    const ledger = (row: GoldGoalFeasibility): string | undefined => row.ledgerPace.windows.length === 0 ? undefined : format.fill(text.ledgerWindows, {
        windows: row.ledgerPace.windows
            .map(window => format.fill(text.ledgerWindow, { days: window.days, pace: formatSignedCopper(window.netCopperPerDay, true, locale), flows: window.cashFlows }))
            .join('; '),
    });

    const farm = (row: GoldGoalFeasibility): string => {
        const evidence = row.farm;
        if (!known(evidence.lowCopperPerHour) || !known(evidence.highCopperPerHour) || !known(evidence.medianCopperPerHour))
            return format.fill(text.farmUnknown, { count: evidence.sessions, days: evidence.windowDays, minimum: evidence.minimumSessions });
        const rates = format.fill(text.farmRates, {
            rates: range(evidence.lowCopperPerHour, evidence.highCopperPerHour, value => formatRate(value, undefined, locale)),
            median: formatRate(evidence.medianCopperPerHour, undefined, locale),
            count: evidence.sessions,
            days: evidence.windowDays,
        });
        const hours = known(evidence.lowHoursPerDay)
            ? known(evidence.highHoursPerDay)
                ? format.fill(text.farmHours, { hours: range(evidence.lowHoursPerDay, evidence.highHoursPerDay, value => format.number(value)) })
                : format.fill(text.farmHoursAtLeast, { hours: format.number(evidence.lowHoursPerDay) })
            : '';
        return `${rates}${hours} ${text.farmNotAdded}`;
    };

    const stock = (row: GoldGoalFeasibility): string => {
        const evidence = row.stock;
        if (!known(evidence.lowCopper) || !known(evidence.highCopper)) return text.stockNone;
        const value = format.fill(text.stockValue, {
            value: range(evidence.lowCopper, evidence.highCopper, copper),
            stacks: evidence.stacks,
            evidenced: evidence.stacksWithOutcomes,
            vendor: evidence.vendorStacks,
        });
        const need = known(evidence.requiredLowCopperPerDay) && known(evidence.requiredHighCopperPerDay)
            ? format.fill(text.stockNeed, { need: range(evidence.requiredLowCopperPerDay, evidence.requiredHighCopperPerDay, copper) })
            : '';
        return `${value}${need} ${text.stockNotAdded}`;
    };

    return { text, verdict, ledger, farm, stock };
};

/**
 * Whether a gold goal's deadline looks reachable: the verdict against the recorded ledger pace and, unless compact,
 * the evidence behind it. Advisory; every figure comes from the server and unknown stays unknown.
 */
export const GoldFeasibilityNote = ({ feasibility, compact = false }: { feasibility: GoldGoalFeasibility; compact?: boolean }) => {
    const { text, verdict, ledger, farm, stock } = useFeasibilityLines();
    const windows = ledger(feasibility);
    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
            <Box sx={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 1 }}>
                <Typography variant='subtitle2' component='span'>{text.title}</Typography>
                <Chip size='small' variant='outlined' color={verdictColors[feasibility.verdict]} label={text[verdictKeys[feasibility.verdict]] ?? ''} />
                {feasibility.containsDemoData && <Chip size='small' variant='outlined' label={text.demoData} />}
            </Box>
            <Typography variant='body2'>{verdict(feasibility)}</Typography>
            {!compact && (
                <>
                    {windows && <Typography variant='body2' color='text.secondary'>{windows}</Typography>}
                    <Typography variant='body2' color='text.secondary'>{farm(feasibility)}</Typography>
                    <Typography variant='body2' color='text.secondary'>{stock(feasibility)}</Typography>
                    <Typography variant='caption' color='text.secondary'>{text.note}</Typography>
                </>
            )}
        </Box>
    );
};
