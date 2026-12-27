// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { ForWorkspace } from '../Members/GroupMembersPage';
import { fairDrawText } from './fairDrawText';

/** Shown only when the workspace has members. Typing names works without it, so a failed read stays quiet. */
export const AddMembersButton = ({ workspaceId, onAdd }: { workspaceId: Guid; onAdd: (names: string[]) => void }) => {
    const text = useTranslation(fairDrawText);
    const [result] = ForWorkspace.use({ workspaceId });
    const members = result.data?.members ?? [];
    return members.length > 0 && <Button variant='outline' onClick={() => onAdd(members.map(member => member.label))}>{text.addMembers}</Button>;
};
