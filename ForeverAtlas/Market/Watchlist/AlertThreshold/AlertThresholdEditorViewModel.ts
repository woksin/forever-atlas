// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { formatPrice, parsePrice } from '../../marketPrice.ts';
import type { SetWatchlistAlertThreshold } from './AlertThreshold';

type Texts = Record<'cleared' | 'saved' | 'failed' | 'refused', string>;

const asText = (copper?: number) => copper == null ? '' : formatPrice(copper);

/** The typed alert band of a watched item: validates it and saves or clears it. */
export class AlertThresholdEditorViewModel {
    private typedBelow: string | undefined = undefined;
    private typedAbove: string | undefined = undefined;
    private savedBelow = '';
    private savedAbove = '';
    busy = false;
    message: { severity: 'success' | 'error'; text: string } | undefined = undefined;

    /** The band the item already has, which the fields show until they are edited. */
    show(belowCopper?: number, aboveCopper?: number) {
        this.savedBelow = asText(belowCopper);
        this.savedAbove = asText(aboveCopper);
    }

    get below() { return this.typedBelow ?? this.savedBelow; }
    get above() { return this.typedAbove ?? this.savedAbove; }

    get belowValue() { return this.below.trim() ? parsePrice(this.below) : undefined; }
    get aboveValue() { return this.above.trim() ? parsePrice(this.above) : undefined; }
    get belowInvalid() { return !!this.below.trim() && (this.belowValue === undefined || this.belowValue < 1); }
    get aboveInvalid() { return !!this.above.trim() && (this.aboveValue === undefined || this.aboveValue < 1); }
    get crossed() {
        const { belowValue, aboveValue } = this;
        return !this.belowInvalid && !this.aboveInvalid && belowValue !== undefined && aboveValue !== undefined && aboveValue <= belowValue;
    }

    setBelow(value: string) { this.typedBelow = value; }
    setAbove(value: string) { this.typedAbove = value; }

    async save(command: SetWatchlistAlertThreshold, workspaceId: string, marketKey: string, itemId: number, text: Texts) {
        if (this.belowInvalid || this.aboveInvalid || this.crossed) return;
        const { belowValue, aboveValue } = this;
        this.busy = true;
        this.message = undefined;
        try {
            command.workspaceId = Guid.parse(workspaceId);
            command.marketKey = marketKey;
            command.itemId = itemId;
            command.belowCopper = belowValue as never;
            command.aboveCopper = aboveValue as never;
            const result = await command.execute();
            this.message = result.isSuccess
                ? { severity: 'success', text: belowValue === undefined && aboveValue === undefined ? text.cleared : text.saved }
                : { severity: 'error', text: result.isValid ? text.failed : text.refused };
        } catch {
            this.message = { severity: 'error', text: text.failed };
        } finally {
            this.busy = false;
        }
    }
}
