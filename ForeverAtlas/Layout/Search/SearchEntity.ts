// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** Only a result's identity and display label; never details, holdings or related character names. */
export interface SearchEntity {
    key: string;
    label: string;
    isSample: boolean;
}
