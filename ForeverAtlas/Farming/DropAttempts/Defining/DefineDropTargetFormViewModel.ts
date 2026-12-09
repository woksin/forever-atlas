// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import { fromLocalInput } from '../../money';
import { AttemptBasis } from '../AttemptBasis';
import { parseEstimate } from '../Tracking/dropAttemptText';
import type { DefineDropTarget } from './Defining';

/** Owns the draft of a new hunted item and submits it through the generated command. */
@injectable()
export class DefineDropTargetFormViewModel {
    itemId: number | null = null;
    name = '';
    basis: AttemptBasis = AttemptBasis.instanceEntry;
    instanceName = '';
    sessionTag = '';
    estimateText = '';
    countFromText = '';
    busy = false;
    error: string | undefined = undefined;

    get estimate() {
        return parseEstimate(this.estimateText);
    }

    get valid() {
        const item = this.itemId !== null && Number.isInteger(this.itemId) && this.itemId > 0 ? this.itemId : 0;
        const basisReady = this.basis === AttemptBasis.manual
            || (this.basis === AttemptBasis.instanceEntry && !!this.instanceName.trim())
            || (this.basis === AttemptBasis.farmSession && !!this.sessionTag);
        return item > 0 && item <= 2147483647 && !!this.name.trim() && basisReady && this.estimate !== undefined
            && (!this.countFromText || !!fromLocalInput(this.countFromText));
    }

    async submit(workspaceId: Guid, define: DefineDropTarget, failure: string) {
        if (!this.valid || this.busy) return;
        this.busy = true;
        this.error = undefined;
        try {
            const [tagKind, ...tagValue] = this.sessionTag.split(':');
            const tag = tagValue.join(':');
            const farmSession = this.basis === AttemptBasis.farmSession;
            define.workspaceId = workspaceId as never;
            define.itemId = this.itemId as number;
            define.name = this.name.trim();
            define.basis = this.basis;
            define.instanceName = (this.basis === AttemptBasis.instanceEntry ? this.instanceName.trim() : undefined) as never;
            define.routeId = (farmSession && tagKind === 'route' ? tag : undefined) as never;
            define.area = (farmSession && tagKind === 'area' ? tag : undefined) as never;
            define.estimatedChance = (this.estimate ?? undefined) as never;
            define.countFrom = fromLocalInput(this.countFromText) as never;
            const outcome = await define.execute();
            if (!outcome.isSuccess) {
                this.error = outcome.validationResults?.map(result => result.message).filter(Boolean).join(' ') || failure;
                return;
            }
            this.itemId = null;
            this.name = '';
            this.estimateText = '';
        } catch {
            this.error = failure;
        } finally {
            this.busy = false;
        }
    }
}
