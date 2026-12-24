// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useSearchParams } from 'react-router-dom';
import { SectionNav } from '../../Design/SectionNav';
import { agendaText } from '../agendaText';
import { type AgendaSectionKey, agendaSections, sectionSearch } from './agendaSections';

/** The section bar shared by the Agenda pages. */
export const AgendaSectionNav = ({ active }: { active: AgendaSectionKey }) => {
    const { sections } = useTranslation(agendaText);
    const [params] = useSearchParams();
    const search = sectionSearch(params);
    return <SectionNav label={sections.aria} active={active}
        sections={agendaSections.map(({ key, path }) => ({ key, label: sections[key], to: { pathname: path, search } }))} />;
};
