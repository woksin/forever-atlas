// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** The part of a command result an import view model reads. */
export interface ImportOutcome<TResponse = unknown> {
    isSuccess: boolean;
    response?: TResponse | null;
    validationResults: readonly { message?: string }[];
}

/** The server's refusal messages joined into one sentence; empty when it gave none. */
export const refusalText = (outcome: Pick<ImportOutcome, 'validationResults'>) =>
    outcome.validationResults.map(result => result.message).filter(Boolean).join(' ');

/** Largest SavedVariables file an import reads, in bytes. */
export const maxImportFileBytes = 16 * 1024 * 1024;

/** Reads a SavedVariables file as UTF-8 text; rejects when it is not valid UTF-8. */
export const readUtf8 = async (file: File) => new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
