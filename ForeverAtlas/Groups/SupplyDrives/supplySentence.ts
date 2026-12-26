// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { fillTemplate } from '../../Localization/fillTemplate.ts';
import type { SupplyTotals } from './SupplyMath';
import { supplyDriveText } from './supplyDriveText.ts';

/** The one sentence that says how far a line has come. Handed-in amounts are never also counted as promised. */
export const supplySentence = ({ open, promised, extra }: Pick<SupplyTotals, 'open' | 'promised' | 'extra'>, amount: number, language: string): string => {
    const text = supplyDriveText.forLocale(language);
    const sentence = fillTemplate(open > 0 ? text.stillNeed : promised > 0 ? text.covered : text.done, { open, amount, promised });
    return extra > 0 ? `${sentence} · ${fillTemplate(text.extra, { extra })}` : sentence;
};
