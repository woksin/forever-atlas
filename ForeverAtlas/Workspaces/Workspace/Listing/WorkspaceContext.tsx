// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Chip } from '@mui/material';
import { CharactersInWorkspace } from '../../../Characters/Roster/Directory/Directory';
import { useSelectedWorkspace } from './useSelectedWorkspace';

/** Region/ruleset summary of the selected workspace, derived from its observed characters. */
export const WorkspaceContext = () => {
    const { selected } = useSelectedWorkspace();
    const [characters] = CharactersInWorkspace.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);
    const labels = Array.from(new Set(characters.data.map(c => `${c.region} · ${c.ruleset}`)));
    return <>{labels.length > 0 ? `Context: ${labels.join(', ')}` : 'Context: not set'}</>;
};

/** Shown only for a demo workspace. */
export const DemoBadge = () => {
    const { selected } = useSelectedWorkspace();
    return selected?.isDemo ? <Chip size='small' color='warning' label='DEMO DATA' /> : null;
};
