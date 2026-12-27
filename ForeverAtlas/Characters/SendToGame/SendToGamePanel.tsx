// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface, TextInput } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { fillTemplate } from '../../Localization/fillTemplate';
import { CharactersInWorkspace } from '../Roster/Directory/Directory';
import { playCommand } from './playCommand';
import { sendToGameText } from './sendToGameText';

/** The Connector command that sends advice for this character to the game. The app itself runs nothing. */
export const SendToGamePanel = ({ workspaceId, characterId, name }: { workspaceId: Guid; characterId: string; name: string }) => {
    const text = useTranslation(sendToGameText);
    const commandId = useId();
    const headingId = useId();
    const [copied, setCopied] = useState<boolean>();
    const [roster] = CharactersInWorkspace.use({ workspaceId });
    // Without the whole list, a shared name would be shown without its code.
    if (!roster.isReady || !roster.hasData) return null;
    const command = playCommand({ id: characterId, name }, roster.data.map(entry => ({ id: entry.id.toString(), name: entry.name.toString() })));
    if (!command) return null;

    const copy = async () => {
        try {
            await navigator.clipboard.writeText(command);
            setCopied(true);
        } catch {
            setCopied(false);
        }
    };

    return (
        <Surface as='section' aria-labelledby={headingId} className='hub-section send-to-game'>
            <h2 id={headingId} className='hub-section__title'>{text.title}</h2>
            <p className='hub-section__text'>{fillTemplate(text.writes, { name })} {text.replaces}</p>
            <label htmlFor={commandId} className='hub-section__subheading'>{text.command}</label>
            <TextInput id={commandId} value={command} readOnly />
            <div><Button variant='outline' onClick={() => void copy()}>{text.copy}</Button></div>
            <p className='hub-section__text' role='status'>{copied !== undefined && (copied ? text.copied : text.copyFailed)}</p>
            <p className='hub-section__text'>{text.reload}</p>
            <p className='hub-section__text hub-section__text--secondary'>{text.needs}</p>
        </Surface>
    );
};
