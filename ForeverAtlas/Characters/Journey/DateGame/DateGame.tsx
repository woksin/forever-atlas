// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useId, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { buildGame, isEarlier, missingMoments, roundsPerGame, type GameMoment, type Round } from './dateGame';
import { dateGameText } from './dateGameText';
import './DateGame.css';

interface Game {
    /** Copied at the start, so a journey imported meanwhile does not change a running game. */
    rounds: Round[];
    index: number;
    chosen?: number;
    score: number;
}

const newGame = (moments: readonly GameMoment[]): Game | undefined => {
    const rounds = buildGame(moments, String(Math.random())) ?? buildGame(moments, '');
    return rounds && { rounds, index: 0, score: 0 };
};

/** One sitting of the game over a character's journey. Nothing is stored. */
export const DateGame = ({ moments, onClose }: { moments: readonly GameMoment[]; onClose: () => void }) => {
    const text = useTranslation(dateGameText);
    const format = useMessageFormat();
    const headingId = useId();
    const [game, setGame] = useState(() => newGame(moments));
    const focusTarget = useRef<HTMLButtonElement>(null);

    const round = game?.rounds[game.index];
    const answered = game?.chosen !== undefined;
    const finished = !!game && !round;

    // Focus follows the game: the first choice of a new round, Next after an answer, Play again at the end.
    useEffect(() => { focusTarget.current?.focus(); }, [game?.index, answered, finished]);

    const choose = (side: number) => {
        if (!game || !round || answered) return;
        setGame({ ...game, chosen: side, score: game.score + (isEarlier(round[side], round[1 - side]) ? 1 : 0) });
    };

    let announcement = '';
    let right = false;
    if (!game) {
        const missing = missingMoments(moments);
        announcement = missing ? format.fill(text.tooFew, { missing }) : text.tooClose;
    } else if (finished) announcement = format.fill(text.score, { score: game.score, rounds: roundsPerGame });
    else if (round && game.chosen !== undefined) {
        const first = isEarlier(round[0], round[1]) ? round[0] : round[1];
        right = round[game.chosen] === first;
        announcement = format.fill(right ? text.right : text.wrong, { first: first.label });
    }

    const choice = (moment: GameMoment, side: number) => (
        <div key={moment.key} className='date-game__choice'>
            <Button ref={side === 0 && !answered ? focusTarget : undefined} variant='outline' className='date-game__button'
                disabled={answered} onClick={() => choose(side)}>
                {moment.label}
            </Button>
            {answered && round && (
                <div className='date-game__reveal'>
                    <strong>{format.instant(moment.at)}</strong>
                    {isEarlier(moment, round[1 - side]) && <span>✓ {text.first}</span>}
                    {game?.chosen === side && <span>{text.chosen}</span>}
                </div>
            )}
        </div>
    );

    return (
        <section className='date-game' aria-labelledby={headingId}>
            <h3 id={headingId} className='date-game__heading'>{text.title}</h3>
            {game && <p className='date-game__text'>{text.intro}</p>}
            {round && (
                <>
                    <p className='date-game__question'>{format.fill(text.round, { round: game.index + 1, rounds: roundsPerGame })}. {text.question}</p>
                    <div className='date-game__choices'>{round.map(choice)}</div>
                </>
            )}
            <p className='date-game__text' role='status' aria-live='polite'>
                {answered && <span aria-hidden='true'>{right ? '✓ ' : '✗ '}</span>}
                {announcement}
            </p>
            <div className='date-game__actions'>
                {round && answered && (
                    <Button ref={focusTarget} onClick={() => setGame({ ...game, index: game.index + 1, chosen: undefined })}>
                        {game.index + 1 < roundsPerGame ? text.next : text.seeScore}
                    </Button>
                )}
                {finished && <Button ref={focusTarget} onClick={() => setGame(newGame(moments))}>{text.again}</Button>}
                <Button ref={game ? undefined : focusTarget} variant='outline' onClick={onClose}>{text.back}</Button>
            </div>
        </section>
    );
};
