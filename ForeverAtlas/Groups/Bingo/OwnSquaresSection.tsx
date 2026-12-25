// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Checkbox, TextArea } from '@cratis/components/Common';
import { fillTemplate } from '../../Localization/fillTemplate';
import { bingoText, builtInTexts } from './bingoText';
import { maxOwnLength, maxOwnSquares, parseOwnSquares } from './ownSquares';

/** The closed section for pasted squares. Nothing changes the card until the player uses them. */
export const OwnSquaresSection = ({ own, onlyOwn, onUse }: {
    own: string;
    onlyOwn: boolean;
    onUse: (own: string, onlyOwn: boolean) => void;
}) => {
    const text = useTranslation(bingoText);
    const id = useId();
    const [draft, setDraft] = useState(own);
    const [only, setOnly] = useState(onlyOwn);
    const { squares, tooLong, overLimit } = parseOwnSquares(draft, builtInTexts);
    const limits = { squares: maxOwnSquares, length: maxOwnLength };

    return (
        <details className='agenda-details'>
            <summary className='bingo-own__summary'>{text.ownHeading}</summary>
            <div className='bingo-own'>
                <label htmlFor={id}>{text.ownLabel}</label>
                <TextArea id={id} rows={8} value={draft} onChange={setDraft} aria-describedby={`${id}-help`} />
                <small id={`${id}-help`} className='bingo-text'>{fillTemplate(text.ownHelp, limits)}</small>
                <Checkbox label={text.onlyOwn} checked={only} onChange={setOnly} />
                {tooLong > 0 && <p className='bingo-text' role='status'>{fillTemplate(text.tooLong, { ...limits, count: tooLong })}</p>}
                {overLimit > 0 && <p className='bingo-text' role='status'>{fillTemplate(text.overLimit, { ...limits, count: overLimit })}</p>}
                <Button className='bingo-action' onClick={() => onUse(draft, only)}>{text.useOwn}</Button>
                <p className='bingo-text' role='status'>
                    {draft === own && only === onlyOwn && squares.length > 0 && fillTemplate(text.ownCount, { count: squares.length })}
                </p>
            </div>
        </details>
    );
};
