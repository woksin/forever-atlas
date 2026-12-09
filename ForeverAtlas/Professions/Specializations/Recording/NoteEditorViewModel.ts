// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { ProfessionSpecialization, RecordProfessionSpecialization } from './Recording';

interface Props {
    scope: { workspaceId: Guid; characterId: Guid; professionKey: string };
    entry?: ProfessionSpecialization;
}

/** The draft of one character's specialization note; an untouched field shows what is recorded. */
export class NoteEditorViewModel {
    name: string | undefined = undefined;
    useTrainer: boolean | undefined = undefined;
    feedback = idleFeedback();
    private props: Props | undefined = undefined;

    handleProps(props: Props) {
        this.props = props;
    }

    get draftName() {
        return this.name ?? this.props?.entry?.name ?? '';
    }

    get draftTrainer() {
        return this.useTrainer ?? !!this.props?.entry?.trainerEvidence;
    }

    get canSave() {
        return !this.feedback.busy && !!this.draftName.trim();
    }

    async save(command: RecordProfessionSpecialization, clear: boolean, failure: string) {
        const scope = this.props!.scope;
        const name = this.draftName.trim();
        const trainer = this.draftTrainer;
        const done = await performCommand(this.feedback, () => {
            command.workspaceId = scope.workspaceId;
            command.characterId = scope.characterId;
            command.professionKey = scope.professionKey;
            command.name = clear ? '' : name;
            command.useTrainerEvidence = !clear && trainer;
            return command.execute();
        }, failure);
        if (done) {
            this.name = undefined;
            this.useTrainer = undefined;
        }
        return done;
    }
}
