// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { ShareCardDialog } from '../../../Exporting/Cards/ShareCardDialog';
import { cardText } from '../../../Exporting/Cards/cardText';
import { PlayedTimeForCharacter } from '../../../Progression/Leveling/PlayedTime/PlayedTime';
import { FeatsInWorkspace } from '../../../Recap/Feats/Feats';
import type { CharacterDetail } from './Detail';

interface CharacterShareCardProps {
    workspaceId: Guid;
    character: CharacterDetail;
}

const CharacterCardDialog = ({ workspaceId, character, onClose }: CharacterShareCardProps & { onClose: () => void }) => {
    const timeZoneId = Intl.DateTimeFormat().resolvedOptions().timeZone;
    const [played] = PlayedTimeForCharacter.use({ workspaceId, characterId: character.id });
    const [feats] = FeatsInWorkspace.use({ workspaceId, timeZoneId });
    const loading = !played.isReady || !feats.isReady;
    return <ShareCardDialog workspaceId={workspaceId} onClose={onClose} source={loading ? undefined : {
        kind: 'character', character,
        played: played.isSuccess && played.isAuthorized ? played.data.find(row => row.id.toString() === character.id.toString()) : undefined,
        feats: feats.isSuccess && feats.isAuthorized ? feats.data?.entries : undefined,
    }} />;
};

export const CharacterShareCard = (props: CharacterShareCardProps) => {
    const [open, setOpen] = useState(false);
    const text = useTranslation(cardText);
    return <>
        <Button size='small' variant='outline' label={text.open} onClick={() => setOpen(true)} />
        {open && <CharacterCardDialog {...props} onClose={() => setOpen(false)} />}
    </>;
};
EOF