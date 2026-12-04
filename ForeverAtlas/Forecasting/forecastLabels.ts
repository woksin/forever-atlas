// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ForecastHorizon } from './ForecastHorizon';
import { ForecastUnavailableReason } from './Baselines/ForecastUnavailableReason';
import { ForecastConfidence } from './Baselines/ForecastConfidence';
import { ConfidenceReason } from './Baselines/ConfidenceReason';
import { NaiveVerdict } from './Baselines/NaiveVerdict';
import { BacktestFailureReason } from './Backtests/BacktestFailureReason';

export const horizonLabels: Record<ForecastHorizon, string> = {
    [ForecastHorizon.sixHours]: '6 hours',
    [ForecastHorizon.oneDay]: '24 hours',
    [ForecastHorizon.sevenDays]: '7 days',
    [ForecastHorizon.thirtyDays]: '30 days',
};

export const unavailableLabels: Record<ForecastUnavailableReason, string> = {
    [ForecastUnavailableReason.none]: '',
    [ForecastUnavailableReason.noObservations]: 'No price observations exist for this series, so no forecast is given.',
    [ForecastUnavailableReason.insufficientHistory]: 'There is not enough price history for this horizon, so no forecast is given.',
    [ForecastUnavailableReason.staleData]: 'The latest price is too old to forecast from, so no forecast is given.',
};

export const confidenceLabels: Record<ForecastConfidence, string> = {
    [ForecastConfidence.low]: 'Low',
    [ForecastConfidence.medium]: 'Medium',
    [ForecastConfidence.high]: 'High',
};

export const confidenceReasonLabels: Record<ConfidenceReason, string> = {
    [ConfidenceReason.agingObservation]: 'Latest observation is more than two hours old',
    [ConfidenceReason.missingObservations]: 'More than a fifth of observations had no price',
    [ConfidenceReason.shortHistory]: 'Fewer than 100 price changes back the range',
    [ConfidenceReason.contentChangeNearby]: 'A verified content change touches this item nearby in time',
};

export const verdictLabels: Record<NaiveVerdict, string> = {
    [NaiveVerdict.baseline]: 'Baseline',
    [NaiveVerdict.notEvaluated]: 'Not enough cutoffs to judge',
    [NaiveVerdict.beatsNaive]: 'Beats naive',
    [NaiveVerdict.noBetterThanNaive]: 'No better than naive',
};

export const failureLabels: Record<BacktestFailureReason, string> = {
    [BacktestFailureReason.noPriceHistory]: 'The price source knew none of the requested series.',
    [BacktestFailureReason.periodShorterThanHorizon]: 'The period is shorter than the horizon, so no cutoff fitted.',
};

export const percent = (value?: number | null): string => (value == null ? 'Unknown' : `${(value * 100).toFixed(1)}%`);
