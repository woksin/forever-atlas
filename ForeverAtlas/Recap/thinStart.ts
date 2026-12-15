// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** A period with fewer samples than this is a thin start: its figure is too small to read as a drop. */
export const thinStartThreshold = 3;

/**
 * Decides whether a period's figure should be shown beside the best finished week.
 * Thin means fewer than {@link thinStartThreshold} samples (a missing sample counts as none).
 * The best is shown only when it exists and is itself backed by enough samples; a thin best would explain nothing.
 */
export const showBestBesideThin = (current: { count: number } | undefined, best: { count: number } | undefined): boolean =>
    (current?.count ?? 0) < thinStartThreshold && best !== undefined && best.count >= thinStartThreshold;
