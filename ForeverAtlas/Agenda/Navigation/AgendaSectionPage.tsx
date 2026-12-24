// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { agendaText } from '../agendaText';
import { AgendaSectionNav } from './AgendaSectionNav';
import type { AgendaSectionKey } from './agendaSections';
import '../agenda.css';

/** Heading and section bar of an Agenda page, with its panels once a workspace is selected. */
export const AgendaSectionPage = ({ section, title, children }: {
    section: AgendaSectionKey;
    title: string;
    children: (workspaceId: string, isDemo: boolean) => ReactNode;
}) => {
    const { page } = useTranslation(agendaText);
    const { selected, isLoading } = useSelectedWorkspace();
    return (
        <section className='agenda-stack agenda-stack--loose'>
            <h1 className='agenda-title'>{title}</h1>
            <AgendaSectionNav active={section} />
            {selected
                ? children(selected.id.toString(), selected.isDemo)
                : <p className='agenda-text agenda-secondary'>{isLoading ? page.loading : page.noWorkspace}</p>}
        </section>
    );
};
