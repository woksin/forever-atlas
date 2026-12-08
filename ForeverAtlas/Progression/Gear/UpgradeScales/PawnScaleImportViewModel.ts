// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback.ts';
import { maximumPawnTagLength, parsePawnScaleTag } from './pawnScaleTag.ts';
import type { SaveScaleCommand } from './ScaleFormViewModel';

type Texts = Parameters<typeof parsePawnScaleTag>[1];

/** Owns the pasted Pawn tag and turns its preview into a new scale. */
export class PawnScaleImportViewModel {
    tag = '';
    readonly saving = idleFeedback();

    type(value: string) {
        this.tag = value.slice(0, maximumPawnTagLength + 1);
    }

    result(texts: Texts) {
        return this.tag ? parsePawnScaleTag(this.tag, texts) : undefined;
    }

    canSave(texts: Texts) {
        const result = this.result(texts);
        return !this.saving.busy && result?.kind === 'preview' && result.mapped.length > 0;
    }

    async save(command: SaveScaleCommand, workspaceId: Guid, texts: Texts, fallback: string) {
        const result = this.result(texts);
        if (!this.canSave(texts) || result?.kind !== 'preview') return undefined;
        const scaleId = Guid.create();
        const saved = await performCommand(this.saving, () => {
            command.workspaceId = workspaceId;
            command.scaleId = scaleId;
            command.name = result.name;
            command.weights = result.mapped.map(({ token, weight }) => ({ token, weight }));
            return command.execute();
        }, fallback);
        return saved ? scaleId.toString() : undefined;
    }
}
