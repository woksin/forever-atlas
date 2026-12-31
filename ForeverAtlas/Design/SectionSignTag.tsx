// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Tag } from '@cratis/components/Display';
import type { SectionSign } from './fold';
import { foldText } from './foldText';

/** The sign on a section title, so a closed section does not hide a failure or an unsaved draft. */
export const SectionSignTag = ({ sign }: { sign: SectionSign }) => {
    const text = useTranslation(foldText);
    return sign ? <>{' '}<Tag severity={sign === 'problem' ? 'danger' : 'warn'} value={text[sign]} /></> : null;
};
