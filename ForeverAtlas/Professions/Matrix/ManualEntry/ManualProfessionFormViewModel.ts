// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback.ts';
import type { RecordProfessionManually } from './ManualEntry';

/** Reads the text as typed, so validity follows the live input and not a blur-time commit. */
const wholeNumber = (text: string, max: number) => {
    const trimmed = text.trim();
    const value = /^\d+$/.test(trimmed) ? Number(trimmed) : Number.NaN;
    return Number.isInteger(value) && value <= max ? value : undefined;
};

/** The draft of one hand-recorded profession skill and the outcome of recording it. */
export class ManualProfessionFormViewModel {
    characterId = '';
    professionKey = '';
    skill = '';
    maxSkill = '';
    feedback = idleFeedback();
    private characters: { characterId: Guid; characterName: string }[] = [];

    handleProps(props: { characters: { characterId: Guid; characterName: string }[] }) {
        this.characters = props.characters;
    }

    get character() {
        return this.characters.find(candidate => candidate.characterId.toString() === this.characterId);
    }

    get skillValue() {
        return wholeNumber(this.skill, 10000);
    }

    get maxValue() {
        return this.maxSkill.trim() === '' ? undefined : wholeNumber(this.maxSkill, 10000);
    }

    get skillIsValid() {
        return this.skill.trim() === '' || this.skillValue !== undefined;
    }

    get maxIsValid() {
        return this.maxSkill.trim() === '' || (this.maxValue !== undefined && this.skillValue !== undefined && this.maxValue >= this.skillValue);
    }

    get isValid() {
        return !!this.character && this.professionKey.trim() !== '' && this.skillValue !== undefined && this.maxIsValid;
    }

    save(command: RecordProfessionManually, failure: string) {
        return performCommand(this.feedback, () => {
            command.characterId = this.character!.characterId;
            command.professionKey = this.professionKey.trim().toLowerCase();
            command.skill = this.skillValue!;
            command.maxSkill = this.maxValue;
            return command.execute();
        }, failure);
    }
}
