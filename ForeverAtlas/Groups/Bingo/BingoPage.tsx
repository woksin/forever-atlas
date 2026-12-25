// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { BingoGame } from './BingoGame';
import { bingoText } from './bingoText';
import '../../Agenda/agenda.css';
import './BingoPage.css';

/** A card of harmless raid night moments. Word, name, ticks and own squares stay in this browser. */
export const BingoPage = () => {
    const text = useTranslation(bingoText);
    const { selected: workspace, isLoading } = useSelectedWorkspace();
    // The game needs no imported data, so it is also open without a workspace.
    const storageId = workspace?.id.toString() ?? 'none';

    return (
        <section className='bingo-page'>
            <h1 className='agenda-title'>{text.title}</h1>
            <p className='bingo-text'>{text.intro}</p>
            <p className='bingo-text'>{text.local}</p>
            {!isLoading && <BingoGame key={storageId} storageId={storageId} />}
        </section>
    );
};
