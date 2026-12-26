// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useRef, useState } from 'react';
import { Guid } from '@cratis/fundamentals';

/**
 * The id a form sends. It stays the same while a reply may have been lost, so sending again records nothing twice.
 * A new one is made after success, and when the form is changed after the server clearly refused it.
 */
export const useSubmissionId = () => {
    const [id, setId] = useState(() => Guid.create());
    const refused = useRef(false);
    const renew = () => {
        refused.current = false;
        setId(Guid.create());
    };
    return {
        id,
        edited: () => { if (refused.current) renew(); },
        refused: () => { refused.current = true; },
        succeeded: renew,
    };
};

export type SubmissionId = ReturnType<typeof useSubmissionId>;
