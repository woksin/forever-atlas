// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ICommandResult } from '@cratis/arc/commands';
import { Guid } from '@cratis/fundamentals';
import type { useAdapterDriftCheck } from '../../../Accounts/Import/AdapterDrift/AdapterDriftNotice';
import type { CharactersText } from '../../charactersText';
import type { ImportAutoBiographerJourney } from '../Importing/Importing';
import type { AutoBiographerJourneyPreview, PreviewAutoBiographerJourney } from '../Previewing/Previewing';

type Text = CharactersText['journeyImport'];
type Review = { fileName: string; content: string; preview: AutoBiographerJourneyPreview };
type Drift = Pick<ReturnType<typeof useAdapterDriftCheck>, 'clear' | 'refuses'>;

const maximumFileBytes = 16 * 1024 * 1024;

/** The sentence a refused command is shown with: unauthorised, the validation messages, or the fallback. */
export const commandFailure = (outcome: Pick<ICommandResult, 'isAuthorized' | 'isValid' | 'validationResults'>, fallback: string, text: Text) => {
    if (!outcome.isAuthorized) return text.unauthorized;
    if (!outcome.isValid) return outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || fallback;
    return fallback;
};

interface Target { workspaceId: string; characterId: string }

/** The preview command with the callback that clears its values once it ran. */
interface PreviewRun { command: PreviewAutoBiographerJourney; clear: () => void }

/** The import command with the callback that clears its values once it ran. */
interface ImportRun { command: ImportAutoBiographerJourney; clear: () => void }

/** Preview then import of one AutoBiographer file for one character; one operation at a time. */
export class JourneyImportViewModel {
    review: Review | undefined = undefined;
    busy = false;
    done = false;
    error: string | undefined = undefined;

    private disposed = false;

    detached() {
        this.disposed = true;
    }

    async choose(file: File | undefined, target: Target, drift: Drift, previewing: PreviewRun, text: Text) {
        if (!file || this.busy) return;

        this.review = undefined;
        this.done = false;
        this.error = undefined;
        drift.clear();
        if (file.size > maximumFileBytes) {
            this.error = text.tooLarge;
            return;
        }

        let failure = text.unreadable;
        this.busy = true;
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            if (await drift.refuses(target.workspaceId, 'autobiographer', [content])) return;
            if (this.disposed) return;
            failure = text.previewFailed;
            const { command } = previewing;
            command.workspaceId = Guid.parse(target.workspaceId);
            command.characterId = Guid.parse(target.characterId);
            command.content = content;
            const outcome = await command.execute();
            if (!outcome.isSuccess || !outcome.response) {
                this.error = commandFailure(outcome, failure, text);
                return;
            }
            this.review = { fileName: file.name, content, preview: outcome.response };
        } catch {
            this.error = failure;
        } finally {
            previewing.clear();
            this.busy = false;
        }
    }

    async confirm(target: Target, importing: ImportRun, text: Text) {
        const review = this.review;
        if (!review || this.busy) return;
        this.busy = true;
        this.error = undefined;
        try {
            const { command } = importing;
            command.workspaceId = Guid.parse(target.workspaceId);
            command.characterId = Guid.parse(target.characterId);
            command.content = review.content;
            const outcome = await command.execute();
            if (outcome.isSuccess) {
                this.done = true;
                this.review = undefined;
            } else {
                this.error = commandFailure(outcome, text.importFailed, text);
            }
        } catch {
            this.error = text.importFailed;
        } finally {
            importing.clear();
            this.busy = false;
        }
    }
}
