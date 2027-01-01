// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export type SettleUpInputIssue =
    | { field: 'players'; kind: 'playerLimit' | 'tooFewPlayers' | 'duplicate'; lines: number[] }
    | { field: 'payments'; kind: 'paymentLimit' | 'amount' | 'duplicateSharer'; lines: number[] }
    | { field: 'payments'; kind: 'unknownPlayer'; lines: number[]; name: string }
    | { field: 'players' | 'payments'; kind: 'unreadable' | 'nameLength'; lines: number[] };
