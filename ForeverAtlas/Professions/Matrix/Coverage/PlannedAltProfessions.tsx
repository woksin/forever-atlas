// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Chip } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { plannedAltsText } from '../../../Characters/PlannedAlts/plannedAltsText';
import { PlannedAltsInWorkspace } from '../../../Characters/PlannedAlts/Shelf/Shelf';
import { Panel } from '../../../Design/Planning';

export const PlannedAltProfessions = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(plannedAltsText);
    const [result] = PlannedAltsInWorkspace.use({ workspaceId });
    if (!result.isReady || !result.isAuthorized || !result.isSuccess) return null;
    const plans = result.data.filter(({ characterId, intent }) => !characterId && (intent.firstProfession || intent.secondProfession));
    if (!plans.length) return null;
    return <Panel title={text.plannedProfessions}>
        <ul>
            {plans.map(({ id, intent }) => <li key={id.toString()}>
                <span>{intent.nameIdea || intent.class}: {[intent.firstProfession, intent.secondProfession].filter(Boolean).join(', ')} </span>
                <Chip label={text.planned} />
            </li>)}
        </ul>
    </Panel>;
};
