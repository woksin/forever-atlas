// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { weeksAhead, weeksToEvenChance, winnersOutOf100, type NextTime } from './keepOrPass';
import { keepOrPassText } from './keepOrPassText';

/** The wait for another one, in words and as three bars. */
export const PassingNow = ({ next }: { next: NextTime }) => {
    const text = useTranslation(keepOrPassText);
    const { fill, locale } = useMessageFormat();
    const even = weeksToEvenChance(next);
    const evenLine = even === undefined ? text.evenNever : even === 1 ? text.evenOne : fill(text.even, { weeks: even.toLocaleString(locale) });

    return (
        <>
            <p className='agenda-text keep-or-pass__answer'>{fill(text.out, { count: winnersOutOf100(next, 8), weeks: 8 })}</p>
            <dl className='keep-or-pass__bars'>
                {weeksAhead.map(weeks => {
                    const count = winnersOutOf100(next, weeks);
                    return (
                        <div key={weeks}>
                            <dt>{fill(text.weeks, { weeks })}</dt>
                            <dd>
                                <span className='keep-or-pass__track' aria-hidden='true'><span style={{ inlineSize: `${count}%` }} /></span>
                                <span>{fill(text.count, { count })}</span>
                            </dd>
                        </div>
                    );
                })}
            </dl>
            <p className='agenda-text'>{evenLine}</p>
            <p className='agenda-text agenda-secondary'>{text.assumption}</p>
        </>
    );
};
