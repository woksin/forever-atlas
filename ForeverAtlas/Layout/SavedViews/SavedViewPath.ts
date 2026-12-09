// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export enum SavedViewPath {
    Today = '/today',
    Agenda = '/agenda',
    Inventory = '/inventory',
    Ledger = '/ledger',
    Market = '/market',
    Progression = '/progression',
}

export const savedViewPath = (pathname: string) => Object.values(SavedViewPath)
    .find(path => path === pathname.toLowerCase().replace(/\/+$/, ''));
