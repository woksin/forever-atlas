// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Tag } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workspacesText } from '../../workspacesText';
import { CharactersInWorkspace } from '../../../Characters/Roster/Directory/Directory';
import { AtlasLink } from '../../../Design/AtlasLink';
import { useSelectedWorkspace } from './useSelectedWorkspace';

/** Region/ruleset summary of the selected workspace, derived from its observed characters. */
export const WorkspaceContext = () => {
    const { context: text } = useTranslation(workspacesText);
    const format = useMessageFormat();
    const { selected } = useSelectedWorkspace();
    const [characters] = CharactersInWorkspace.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);
    const labels = Array.from(new Set(characters.data.map(c => `${c.region} · ${c.ruleset}`)));
    return <>{labels.length > 0 ? format.fill(text.set, { labels: labels.join(', ') }) : text.notSet}</>;
};

/** Shown only for a demo workspace. */
export const DemoBadge = () => {
    const { context: text } = useTranslation(workspacesText);
    const { selected } = useSelectedWorkspace();
    if (!selected?.isDemo) return null;
    return <>
        <Tag severity='warn' value={text.demoData} />
        <span className='topbar__demo-note'><span className='topbar__demo-prefix'>{text.demoNote}</span><AtlasLink to='/welcome'>{text.demoSetup}</AtlasLink></span>
    </>;
};
