// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** What the button that starts a split from a run says, by the number of ticked items. */
export const startFromRunLabel = (
    count: number,
    text: { startEmpty: string; startOne: string; start: string },
    fill: (template: string, values: { count: number }) => string,
) => {
    if (count === 0) return text.startEmpty;
    return count === 1 ? text.startOne : fill(text.start, { count });
};
