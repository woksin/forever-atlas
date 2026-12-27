// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, TextArea } from '@cratis/components/Common';
import { fillTemplate } from '../../Localization/fillTemplate';
import { drawOrder, namesCode } from './fairDraw';
import { fairDrawText } from './fairDrawText';

export const DrawResult = ({ names, word, onAgain }: { names: readonly string[]; word: string; onAgain: () => void }) => {
    const text = useTranslation(fairDrawText);
    const heading = useRef<HTMLHeadingElement>(null);
    const [failed, setFailed] = useState<boolean>();
    const order = drawOrder(names, word);
    const code = namesCode(names);
    const copyText = [fillTemplate(text.copyHeading, { word, code }), ...order.map((name, index) => `${index + 1}. ${name}`)].join('\n');

    // The form that had focus is gone, so the result takes it and is read out.
    useEffect(() => { heading.current?.focus(); }, []);

    const copy = async () => {
        try {
            await navigator.clipboard.writeText(copyText);
            setFailed(false);
        } catch {
            setFailed(true);
        }
    };

    return (
        <section className='agenda-stack'>
            <h2 className='agenda-heading' ref={heading} tabIndex={-1}>{text.result}</h2>
            <ol className='fair-draw__order'>{order.map(name => <li key={name}>{name}</li>)}</ol>
            <p className='agenda-text agenda-wrap'>{fillTemplate(text.resultWord, { word })}</p>
            <p className='agenda-text'>{fillTemplate(text.namesCode, { code })}</p>
            <p className='agenda-text agenda-secondary'>{text.check}</p>
            <div className='agenda-inline'>
                <Button onClick={copy}>{text.copy}</Button>
                <Button variant='outline' onClick={onAgain}>{text.again}</Button>
            </div>
            <p className='agenda-text' role='status'>{failed !== undefined && (failed ? text.copyFailed : text.copied)}</p>
            {failed && <TextArea aria-label={text.copyFailed} value={copyText} readOnly rows={8} />}
        </section>
    );
};
