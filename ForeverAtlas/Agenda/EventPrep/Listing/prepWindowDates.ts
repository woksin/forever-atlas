// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { PrepWindow } from './Listing';

export const prepDueAt = ({ details }: PrepWindow): number => new Date(details.startsAt).getTime() - details.leadHours * 3600000;
export const prepEndsAt = ({ details }: PrepWindow): number => new Date(details.endsAt).getTime();
