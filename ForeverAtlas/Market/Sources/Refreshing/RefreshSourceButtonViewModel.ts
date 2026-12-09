// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import type { useSourcesLabels } from '../useSourcesLabels';
import type { RefreshMarketData } from './Refreshing';

type Labels = ReturnType<typeof useSourcesLabels>;

/** What the button says after a refresh. */
export interface RefreshMessage {
    severity: 'success' | 'warn' | 'error';
    text: string;
}

const failureKeys: Record<string, 'disabled' | 'unknownProvider' | 'notSupported' | 'unavailable' | 'rateLimited' | 'cooldown' | 'unauthorized' | 'schemaChanged' | 'noData'> = {
    'disabled': 'disabled',
    'unknown-provider': 'unknownProvider',
    'not-supported': 'notSupported',
    'unavailable': 'unavailable',
    'rate-limited': 'rateLimited',
    'refresh-cooldown': 'cooldown',
    'unauthorized': 'unauthorized',
    'schema-changed': 'schemaChanged',
    'no-data': 'noData',
};

/** Runs one market-data refresh and says what was stored, or why nothing was. */
@injectable()
export class RefreshSourceButtonViewModel {
    busy = false;
    message: RefreshMessage | undefined = undefined;

    async refresh(command: RefreshMarketData, providerId: string, { text: sources, format }: Labels) {
        const text = sources.refresh;
        this.busy = true;
        this.message = undefined;
        try {
            command.providerId = providerId;
            const result = await command.execute();
            const outcome = result.response;
            if (!result.isSuccess || !outcome) {
                this.message = { severity: 'error', text: text.failed };
            } else if (!outcome.succeeded) {
                const failureKey = failureKeys[outcome.failureClass ?? ''];
                const reason = failureKey ? text.failure[failureKey] : text.failure.other;
                this.message = { severity: outcome.markets > 0 ? 'warn' : 'error', text: outcome.markets > 0 ? format.fill(text.stillStored, { reason, markets: outcome.markets }) : reason };
            } else {
                const rejected = outcome.rejectedRows > 0 ? format.fill(text.rejected, { count: outcome.rejectedRows }) : '';
                this.message = { severity: 'success', text: format.fill(text.stored, { snapshots: outcome.snapshots.toLocaleString(format.locale ?? 'en-US'), items: outcome.items, markets: outcome.markets }) + rejected };
            }
        } catch {
            this.message = { severity: 'error', text: text.failed };
        } finally {
            this.busy = false;
        }
    }
}
