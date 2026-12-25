// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { completedLines, freeCell, type Square } from './bingoCard';
import { bingoText } from './bingoText';

/** The five by five card. Every cell is a button; the free one stays ticked. */
export const BingoCardGrid = ({ cells, ticked, onToggle }: {
    cells: readonly (Square | null)[];
    ticked: ReadonlySet<number>;
    onToggle: (id: string) => void;
}) => {
    const text = useTranslation(bingoText);
    // The browser hyphenates long words only when it knows the language.
    const language = useLocale()?.locale ?? 'en';
    const inLine = new Set(completedLines(ticked).flat());
    return (
        <div className='bingo-card' role='group' aria-label={text.card} lang={language}>
            {cells.map((square, cell) => {
                const pressed = cell === freeCell || ticked.has(cell);
                return (
                    <Button key={square?.id ?? ''} variant='outline' tone='neutral' aria-pressed={pressed}
                        aria-disabled={!square || undefined} onClick={() => square && onToggle(square.id)}
                        className={inLine.has(cell) ? 'bingo-square bingo-square--line' : 'bingo-square'}>
                        <span className='bingo-square__mark' aria-hidden='true'>{inLine.has(cell) ? '✓✓' : pressed ? '✓' : ''}</span>
                        <span>{square?.text ?? text.free}</span>
                        {inLine.has(cell) && <span className='bingo-square__hidden'>. {text.inLine}</span>}
                    </Button>
                );
            })}
        </div>
    );
};
