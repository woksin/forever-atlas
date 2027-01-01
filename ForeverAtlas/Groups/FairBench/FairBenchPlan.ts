// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export interface FairBenchPlan {
    bench: readonly { name: string; timesSatOut: number }[];
    keptForRole: readonly { name: string; role: 'tank' | 'healer' }[];
    missing: readonly { role: 'tank' | 'healer'; count: number }[];
    nextList: string;
}
