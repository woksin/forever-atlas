// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../../Exporting/ExportNotice';
import { useEffect, useId, useRef, useState, type FormEvent, type ReactNode } from 'react';
import { Button, TextInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Dropdown } from '@cratis/components/Dropdown';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { addonText } from '../addonText';
import { setAddonExportLocale } from './downloadAddonExport';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { FoldedSection } from '../../Design/FoldedSection';
import { Panel } from '../../Design/Planning';
import { QueryState } from '../../Design/QueryState';
import './AddonExportForm.css';

interface AddonExportFormProps {
    workspaceId: Guid;
    initialCharacterId?: string;
    characterIds?: readonly string[];
    title: string;
    description: string;
    downloadLabel: string;
    failureMessage: string;
    fold?: { choice: boolean | undefined; onChoose: (open: boolean) => void };
    options?: (busy: boolean) => ReactNode;
    download: (characterId: string, characterKey: string, signal: AbortSignal) => Promise<string[]>;
}

export const AddonExportForm = ({ workspaceId, initialCharacterId = '', characterIds, title, description, downloadLabel, failureMessage, fold, options, download }: AddonExportFormProps) => {
    const { form: text } = useTranslation(addonText);
    const format = useMessageFormat();
    const [roster] = CharactersInWorkspace.use({ workspaceId });
    const [character, setCharacter] = useState(initialCharacterId);
    const [characterKey, setCharacterKey] = useState('');
    const [errors, setErrors] = useState<string[]>([]);
    const [busy, setBusy] = useState(false);
    const id = useId();
    const request = useRef<AbortController | null>(null);
    const characters = roster.data.filter(entry => !entry.isDemo && (!characterIds || characterIds.includes(entry.id.toString())));
    const characterId = characters.some(entry => entry.id.toString() === character) ? character : '';

    useEffect(() => () => request.current?.abort(), []);

    const submit = async (event: FormEvent) => {
        event.preventDefault();
        if (!characterId || !characterKey || request.current) return;
        const controller = new AbortController();
        request.current = controller;
        setBusy(true);
        setErrors([]);
        try {
            setAddonExportLocale(format.locale);
            const refusals = await download(characterId, characterKey, controller.signal);
            if (!controller.signal.aborted) setErrors(refusals);
        } catch {
            if (!controller.signal.aborted) setErrors([failureMessage]);
        } finally {
            request.current = null;
            if (!controller.signal.aborted) setBusy(false);
        }
    };

    const body = (
        <QueryState {...roster} hasData={roster.hasData} isEmpty={characters.length === 0} emptyMessage={text.importFirst}>
            <p className='addon-export-form__description'>{description}</p>
            <ExportNotice audience={ExportAudience.Private} />
            <form className='addon-export-form' onSubmit={submit}>
                <div className='addon-export-form__field addon-export-form__field--character'>
                    <label id={`${id}-character-label`} htmlFor={`${id}-character`}>{text.character}</label>
                    <Dropdown<string | null> id={`${id}-character`} aria-labelledby={`${id}-character-label`} placeholder='' disabled={busy}
                        value={characterId || null}
                        onChange={next => { if (next == null) return; setCharacter(next); setCharacterKey(''); setErrors([]); }}
                        options={characters.map(entry => ({ value: entry.id.toString(), label: entry.name.toString() }))} />
                </div>
                <div className='addon-export-form__field'>
                    <label htmlFor={`${id}-key`}>{text.characterKey}</label>
                    <TextInput id={`${id}-key`} required value={characterKey} disabled={busy} autoComplete='off' spellCheck={false}
                        aria-describedby={`${id}-key-help`} onChange={value => { setCharacterKey(value); setErrors([]); }} />
                    <small id={`${id}-key-help`} className='addon-export-form__help'>{text.characterKeyHelp}</small>
                </div>
                {options?.(busy)}
                <Button type='submit' variant='outline' disabled={busy || !characterId || !characterKey}>
                    {busy ? text.preparing : downloadLabel}
                </Button>
                {errors.length > 0 && <Message severity='error' text={errors.join(' ')} />}
            </form>
        </QueryState>
    );
    if (!fold) return <Panel title={title}>{body}</Panel>;
    const problem = errors.length > 0 || !roster.isAuthorized || (roster.isReady && !roster.isPerforming && !roster.isSuccess);
    return <FoldedSection title={title} level='h2' {...fold} sign={problem ? 'problem' : characterKey ? 'unsaved' : undefined}>{body}</FoldedSection>;
};
