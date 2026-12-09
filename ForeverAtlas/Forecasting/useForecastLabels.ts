// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { ForecastHorizon } from './ForecastHorizon';
import { ForecastUnavailableReason } from './Baselines/ForecastUnavailableReason';
import { ForecastConfidence } from './Baselines/ForecastConfidence';
import { ConfidenceReason } from './Baselines/ConfidenceReason';
import { NaiveVerdict } from './Baselines/NaiveVerdict';
import { BacktestFailureReason } from './Backtests/BacktestFailureReason';
import { BacktestStatus } from './Backtests/Listing/BacktestStatus';
import { MissingDataPolicy } from './Index/PriceBaskets/MissingDataPolicy';
import { forecastingText } from './forecastingText';

/** Localized labels for the forecasting enums and the shared percent presentation. */
export const useForecastLabels = () => {
    const text = useTranslation(forecastingText);
    const format = useMessageFormat();
    const horizonLabels: Record<ForecastHorizon, string> = {
        [ForecastHorizon.sixHours]: text.horizons.sixHours,
        [ForecastHorizon.oneDay]: text.horizons.oneDay,
        [ForecastHorizon.sevenDays]: text.horizons.sevenDays,
        [ForecastHorizon.thirtyDays]: text.horizons.thirtyDays,
    };
    const unavailableLabels: Record<ForecastUnavailableReason, string> = {
        [ForecastUnavailableReason.none]: text.unavailable.none,
        [ForecastUnavailableReason.noObservations]: text.unavailable.noObservations,
        [ForecastUnavailableReason.insufficientHistory]: text.unavailable.insufficientHistory,
        [ForecastUnavailableReason.staleData]: text.unavailable.staleData,
    };
    const confidenceLabels: Record<ForecastConfidence, string> = {
        [ForecastConfidence.low]: text.confidence.low,
        [ForecastConfidence.medium]: text.confidence.medium,
        [ForecastConfidence.high]: text.confidence.high,
    };
    const confidenceReasonLabels: Record<ConfidenceReason, string> = {
        [ConfidenceReason.agingObservation]: text.confidenceReasons.agingObservation,
        [ConfidenceReason.missingObservations]: text.confidenceReasons.missingObservations,
        [ConfidenceReason.shortHistory]: text.confidenceReasons.shortHistory,
        [ConfidenceReason.contentChangeNearby]: text.confidenceReasons.contentChangeNearby,
        [ConfidenceReason.aggregatedHistory]: text.confidenceReasons.aggregatedHistory,
    };
    const verdictLabels: Record<NaiveVerdict, string> = {
        [NaiveVerdict.baseline]: text.verdicts.baseline,
        [NaiveVerdict.notEvaluated]: text.verdicts.notEvaluated,
        [NaiveVerdict.beatsNaive]: text.verdicts.beatsNaive,
        [NaiveVerdict.noBetterThanNaive]: text.verdicts.noBetterThanNaive,
    };
    const failureLabels: Record<BacktestFailureReason, string> = {
        [BacktestFailureReason.noPriceHistory]: text.failures.noPriceHistory,
        [BacktestFailureReason.periodShorterThanHorizon]: text.failures.periodShorterThanHorizon,
        [BacktestFailureReason.modelVersionsUnavailable]: text.failures.modelVersionsUnavailable,
    };
    const statusLabels: Record<BacktestStatus, string> = {
        [BacktestStatus.requested]: text.statuses.requested,
        [BacktestStatus.completed]: text.statuses.completed,
        [BacktestStatus.failed]: text.statuses.failed,
        [BacktestStatus.cancelled]: text.statuses.cancelled,
    };
    const policyLabels: Record<MissingDataPolicy, string> = {
        [MissingDataPolicy.excludeAndRenormalise]: text.policies.excludeAndRenormalise,
        [MissingDataPolicy.suppressPoint]: text.policies.suppressPoint,
    };
    const policyExplanations: Record<MissingDataPolicy, string> = {
        [MissingDataPolicy.excludeAndRenormalise]: text.policyExplanations.excludeAndRenormalise,
        [MissingDataPolicy.suppressPoint]: text.policyExplanations.suppressPoint,
    };
    /** A ratio as a percentage with one decimal; unknown is never shown as zero. */
    const percent = (value?: number | null): string => (value == null ? text.common.unknown : `${format.number(value * 100, 1)}%`);
    /** A share as a whole percentage. */
    const percentOf = (share: number): string => `${format.number(Math.round(share * 100))}%`;
    return { horizonLabels, unavailableLabels, confidenceLabels, confidenceReasonLabels, verdictLabels, failureLabels, statusLabels, policyLabels, policyExplanations, percent, percentOf };
};
