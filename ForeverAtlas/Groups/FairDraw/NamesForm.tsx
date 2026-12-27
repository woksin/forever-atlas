// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState, type FormEvent, type ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, TextArea } from '@cratis/components/Common';
import { fillTemplate } from '../../Localization/fillTemplate';
import { maxNames, parseNames } from './fairDraw';
import { fairDrawText } from './fairDrawText';

export const NamesForm = ({ draft, focusFirst, onChange, onLock, children }: {
    draft: string;
    /** Set after starting again, when the button that had focus is gone. */
    focusFirst: boolean;
    onChange: (draft: string) => void;
    onLock: (names: string[]) => void;
    /** More ways to fill in names. */
    children?: ReactNode;
}) => {
    const text = useTranslation(fairDrawText);
    const id = useId();
    const [submitted, setSubmitted] = useState(false);
    const { names, repeated, overLimit } = parseNames(draft);
    const tooFew = submitted && names.length < 2;

    const lock = (event: FormEvent) => {
        event.preventDefault();
        setSubmitted(true);
        if (names.length >= 2) onLock(names);
    };

    return (
        <form className='agenda-stack' onSubmit={lock} noValidate>
            <label htmlFor={id}>{text.names}</label>
            <TextArea id={id} autoFocus={focusFirst} rows={6} value={draft} onChange={onChange} aria-describedby={`${id}-help ${id}-notes`} aria-invalid={tooFew || undefined} />
            <small id={`${id}-help`} className='agenda-secondary'>{fillTemplate(text.namesHelp, { limit: maxNames })}</small>
            <div id={`${id}-notes`} role='status' className='agenda-stack agenda-stack--tight'>
                {tooFew && <p className='agenda-text'>{text.tooFew}</p>}
                {repeated.length > 0 && <p className='agenda-text agenda-wrap'>{fillTemplate(text.repeated, { names: repeated.join(', ') })}</p>}
                {overLimit > 0 && <p className='agenda-text'>{fillTemplate(text.overLimit, { limit: maxNames, count: overLimit })}</p>}
            </div>
            <div className='agenda-inline'>
                <Button type='submit'>{text.lock}</Button>
                {children}
            </div>
        </form>
    );
};
