// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { MouseEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { AtlasLink } from '../Design/AtlasLink';
import { companionPath } from './companionRoutes';
import { companionText } from './companionText';

const openWindow = (event: MouseEvent<HTMLAnchorElement>) => {
    const modified = event.altKey || event.ctrlKey || event.metaKey || event.shiftKey;
    if (event.button !== 0 || modified) return;
    event.preventDefault();
    window.open(event.currentTarget.href, '_blank', 'popup,width=420,height=680,noopener,noreferrer');
};

export const CompanionStripLink = ({ workspaceId }: { workspaceId: string }) => {
    const text = useTranslation(companionText);
    const url = `${companionPath}?${new URLSearchParams({ workspace: workspaceId })}`;
    return <AtlasLink href={url} target='_blank' rel='noopener noreferrer' onClick={openWindow} style={{ alignSelf: 'flex-start' }}>{text.open}</AtlasLink>;
};
