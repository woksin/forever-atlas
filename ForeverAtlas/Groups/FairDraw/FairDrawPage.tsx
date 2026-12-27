// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { AddMembersButton } from './AddMembersButton';
import { DrawResult } from './DrawResult';
import { addNames } from './fairDraw';
import { fairDrawText } from './fairDrawText';
import { NamesForm } from './NamesForm';
import { WordForm } from './WordForm';
import '../../Agenda/agenda.css';
import './FairDrawPage.css';

/** A draw anyone can repeat: first the names, then a word, then the order. Nothing is stored, so leaving the page forgets it. */
export const FairDrawPage = () => {
    const text = useTranslation(fairDrawText);
    const { selected: workspace } = useSelectedWorkspace();
    const [draft, setDraft] = useState('');
    const [names, setNames] = useState<readonly string[]>();
    const [word, setWord] = useState<string>();
    const [restarted, setRestarted] = useState(false);

    const startAgain = () => {
        setRestarted(true);
        setNames(undefined);
        setWord(undefined);
    };

    return (
        <section className='agenda-stack agenda-stack--loose fair-draw'>
            <h1 className='agenda-title'>{text.title}</h1>
            <p className='agenda-text agenda-secondary'>{text.intro}</p>
            <p className='agenda-text agenda-secondary'>{text.local}</p>
            {!names && <NamesForm draft={draft} focusFirst={restarted} onChange={setDraft} onLock={setNames}>
                {workspace && !workspace.isDemo && <AddMembersButton workspaceId={Guid.parse(workspace.id.toString())}
                    onAdd={members => setDraft(current => addNames(current, members))} />}
            </NamesForm>}
            {names && word === undefined && <WordForm names={names} onDraw={setWord} onAgain={startAgain} />}
            {names && word !== undefined && <DrawResult names={names} word={word} onAgain={startAgain} />}
        </section>
    );
};
