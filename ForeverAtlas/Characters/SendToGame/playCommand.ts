// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export interface NamedCharacter {
    id: string;
    name: string;
}

const codeLength = 6;
const plainName = /^[\p{L}\p{M}\p{N}]+$/u;
// The name comes from an imported file and ends up in a shell, so anything a shell could act on is refused.
const quotableName = /^[\p{L}\p{M}\p{N}][\p{L}\p{M}\p{N} '_.#-]*$/u;

/**
 * The Connector command for one character, or undefined when the name is not safe to paste in a shell.
 * A shared name gets the code that PlayCaches.CodeOf makes from the same character id.
 */
export const playCommand = (character: NamedCharacter, all: readonly NamedCharacter[]): string | undefined => {
    const { id, name } = character;
    if (!quotableName.test(name)) return undefined;
    const isShared = all.some(other => other.id !== id && other.name.toLowerCase() === name.toLowerCase());
    // The Connector reads what follows the last # as a code, so a name with # always needs one.
    const target = isShared || name.includes('#') ? `${name}#${id.replace(/-/g, '').slice(0, codeLength).toLowerCase()}` : name;
    return `ForeverAtlas.Connector play ${plainName.test(target) ? target : `"${target}"`}`;
};
