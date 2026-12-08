// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ICommandResult } from '@cratis/arc/commands';

/** The server's validation message when it refused the file, otherwise the fallback. */
export const serverMessage = (outcome: Pick<ICommandResult, 'isValid' | 'validationResults'>, fallback: string) =>
    (!outcome.isValid && outcome.validationResults.map(result => result.message).filter(Boolean).join(' ')) || fallback;
