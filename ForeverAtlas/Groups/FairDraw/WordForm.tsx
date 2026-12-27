// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef, useState, type FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { fillTemplate } from '../../Localization/fillTemplate';
import { isWord, namesCode } from './fairDraw';
import { fairDrawText } from './fairDrawText';

/** The second step. The names are only shown here, because changing them after the word is known would decide the draw. */
export const WordForm = ({ names, onDraw, onAgain }: { names: readonly string[]; onDraw: (word: string) => void; onAgain: () => void }) => {
    const text = useTranslation(fairDrawText);
    const heading = useRef<HTMLHeadingElement>(null);
    const [word, setWord] = useState('');
    const [submitted, setSubmitted] = useState(false);

    // The form that had focus is gone. The heading, not the field, so the names and code are read before the word.
    useEffect(() => { heading.current?.focus(); }, []);

    const draw = (event: FormEvent) => {
        event.preventDefault();
        setSubmitted(true);
        if (isWord(word)) onDraw(word.trim());
    };

    return (
        <form className='agenda-stack' onSubmit={draw} noValidate>
            <h2 className='agenda-heading' ref={heading} tabIndex={-1}>{fillTemplate(text.locked, { count: names.length })}</h2>
            <p className='agenda-text agenda-wrap'>{names.join(', ')}</p>
            <p className='agenda-text'>{fillTemplate(text.namesCode, { code: namesCode(names) })}</p>
            <LabeledTextInput label={text.word} help={text.wordHelp} value={word} onChange={setWord} maxLength={40} required autoComplete='off'
                error={submitted && !isWord(word) ? text.wordMissing : undefined} />
            <div className='agenda-inline'>
                <Button type='submit'>{text.draw}</Button>
                <Button variant='outline' onClick={onAgain}>{text.again}</Button>
            </div>
        </form>
    );
};
