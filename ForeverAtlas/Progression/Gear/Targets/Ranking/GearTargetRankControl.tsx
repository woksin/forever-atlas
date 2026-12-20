// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Message } from '@cratis/components/Display';
import { idleFeedback, performCommand } from '../../../../Design/Commands/commandFeedback';
import { gearTargetText } from '../gearTargetText';
import type { GearTargetRow } from '../ReadingBoard/ReadingBoard';
import { RankGearTarget } from './Ranking';

export const GearTargetRankControl = ({ target, rankedCount, label, disabled }: {
    target: GearTargetRow; rankedCount: number; label: string; disabled: boolean;
}) => {
    const text = useTranslation(gearTargetText);
    const [command] = RankGearTarget.use();
    const [feedback] = useState(idleFeedback);
    const [busy, setBusy] = useState(false);
    const [failed, setFailed] = useState(false);
    const positions = rankedCount + (target.rank == null ? 1 : 0);

    const chooseRank = async (value: string) => {
        if (feedback.busy) return;
        setBusy(true);
        setFailed(false);
        const accepted = await performCommand(feedback, () => {
            command.workspaceId = target.workspaceId;
            command.characterId = target.characterId;
            command.slot = target.slot;
            command.itemId = target.itemId;
            command.rank = value ? Number(value) : undefined;
            return command.execute();
        }, text.rankFailed);
        setFailed(!accepted);
        setBusy(false);
    };

    return <div className='gear-stack gear-stack--tight'>
        <label className='gear-row'>
            {text.rank}
            <select aria-label={label} value={target.rank ?? ''} onChange={event => void chooseRank(event.target.value)} disabled={disabled || busy}>
                <option value=''>{text.unranked}</option>
                {Array.from({ length: positions }, (_, index) => index + 1).map(rank => <option key={rank} value={rank}>{rank}</option>)}
            </select>
        </label>
        {failed && <Message severity='error' text={text.rankFailed} />}
    </div>;
};
