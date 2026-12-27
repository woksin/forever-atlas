// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import { DateOnly } from '@cratis/fundamentals';
import { useSearchParams } from 'react-router-dom';

/** The address parameter another page uses to send a date to the planning form. */
export const plannedRunDateParameter = 'runDate';

/** The date from the address, or nothing when it is not a real date. */
const parseDate = (value: string | null): string | undefined => {
    if (!value) return undefined;
    try {
        return DateOnly.parse(value).toString();
    } catch {
        return undefined;
    }
};

/** A date sent in the address is read once and then removed, so a reload does not fill it in again. */
export const usePlannedRunDate = (headingId: string): string | undefined => {
    const [search, setSearch] = useSearchParams();
    const [date] = useState(() => parseDate(search.get(plannedRunDateParameter)));
    useEffect(() => {
        if (!search.has(plannedRunDateParameter)) return;
        document.getElementById(headingId)?.scrollIntoView();
        setSearch(current => {
            const next = new URLSearchParams(current);
            next.delete(plannedRunDateParameter);
            return next;
        }, { replace: true });
    }, [headingId, search, setSearch]);
    return date;
};
