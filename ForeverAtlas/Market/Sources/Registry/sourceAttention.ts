// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { createContext, useContext, useEffect } from 'react';
import type { SectionSign } from '../../../Design/fold';

export const SourceAttentionContext = createContext<(sign: SectionSign) => void>(() => undefined);

/** Lets a source's controls mark the title of the section they are in, which may be closed. */
export const useSourceAttention = (sign: SectionSign) => {
    const report = useContext(SourceAttentionContext);
    useEffect(() => report(sign), [report, sign]);
};
