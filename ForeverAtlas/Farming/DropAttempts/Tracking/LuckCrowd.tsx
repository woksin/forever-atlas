// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText } from '../../farmingText';
import { formatChance } from './dropAttemptText';
import { attemptsForChance, huntersWhoSawIt } from './hundredHunters';
import './LuckCrowd.css';

const hunters = Array.from({ length: 100 }, (_, index) => index);

interface LuckCrowdProps {
    chance: number;
    chanceSeenByNow: number;
    attempts: number;
    obtained: boolean;
}

/** The luck figure as a crowd: a hundred imagined hunters with the player's own estimate and attempts. */
export const LuckCrowd = ({ chance, chanceSeenByNow, attempts, obtained }: LuckCrowdProps) => {
    const { luck } = useTranslation(farmingText).drop;
    const locale = useLocale()?.formatLocale;
    const seen = huntersWhoSawIt(chanceSeenByNow);
    const number = (value: number) => value.toLocaleString(locale);
    const milestones = [{ label: luck.even, needed: attemptsForChance(chance, 0.5) }, { label: luck.nineInTen, needed: attemptsForChance(chance, 0.9) }];
    const distance = (needed: number) => needed <= attempts ? luck.passed : fillTemplate(luck.left, { count: number(needed - attempts) });

    return (
        <div className='luck-crowd'>
            <div className='luck-crowd__hunters' aria-hidden='true'>
                {hunters.map(index => <span key={index} className={index < seen ? 'luck-crowd__hunter luck-crowd__hunter--seen' : 'luck-crowd__hunter'} />)}
            </div>
            <div className='luck-crowd__text'>
                <p>{fillTemplate(luck.crowd, { attempts: number(attempts), seen: number(seen), hunting: number(100 - seen) })}</p>
                <dl>
                    {milestones.map(({ label, needed }) => (
                        <div key={label}>
                            <dt>{label}</dt>
                            <dd>
                                {needed === undefined ? luck.tooMany : fillTemplate(luck.total, { count: number(needed) })}
                                {needed !== undefined && !obtained && ` · ${distance(needed)}`}
                            </dd>
                        </div>
                    ))}
                </dl>
                {!obtained && <p className='luck-crowd__memory'>{fillTemplate(luck.memory, { chance: formatChance(chance, locale) })}</p>}
            </div>
        </div>
    );
};
