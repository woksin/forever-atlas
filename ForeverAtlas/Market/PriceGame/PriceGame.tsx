// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { AtlasLinkButton } from '../../Design/AtlasLink';
import { useEvidenceAgeLimits } from '../../Design/EvidenceAgeContext';
import { QueryState } from '../../Design/QueryState';
import { isItemIdLabel, ItemLabel, useItemNames, type ItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { fillTemplate } from '../../Localization/fillTemplate';
import { FreshnessChip } from '../MarketChips';
import { ScreenerPricesInWorkspace } from '../Prices/Current/Screener';
import { useMarketFormat } from '../useMarketFormat';
import { readBestStreak, writeBestStreak } from './bestStreakStorage';
import { buildGame, minimumItems, roundsPerGame, usableItems, type GameItem, type Round } from './priceGame';
import { priceGameText } from './priceGameText';

interface Game {
    /** Copied at the start, so later price updates do not change a running game. */
    rounds: Round[];
    names: ItemNames;
    index: number;
    chosen?: number;
    score: number;
}

/** One sitting of the game in one workspace and market. Remount it to reset. */
export const PriceGame = ({ workspaceId, marketKey }: { workspaceId: Guid; marketKey: string }) => {
    const text = useTranslation(priceGameText);
    const { price: formatPrice } = useMarketFormat();
    const [prices] = ScreenerPricesInWorkspace.use({ workspaceId, marketKey });
    const names = useItemNames(workspaceId);
    const limits = useEvidenceAgeLimits();
    const items = usableItems(prices.data.filter(price => price.marketKey === marketKey), price =>
        names.get(price.itemId)?.name ?? (isItemIdLabel(price.itemId, price.itemName) ? undefined : price.itemName), limits);
    const [game, setGame] = useState<Game>();
    // Whether ten pairs exist does not depend on the seed.
    const canPlay = !game && !!buildGame(items, 0);
    const [streak, setStreak] = useState(0);
    const [best, setBest] = useState(() => readBestStreak());
    const focusTarget = useRef<HTMLButtonElement>(null);

    const round = game?.rounds[game.index];
    const answered = game?.chosen !== undefined;
    const finished = !!game && !round;

    // Focus follows the game: the first choice of a new round, Next after an answer, Play again at the end.
    useEffect(() => { focusTarget.current?.focus(); }, [game?.index, answered, finished]);

    const start = () => {
        const rounds = buildGame(items, Math.floor(Math.random() * 4294967296));
        setGame(rounds && {
            rounds, index: 0, score: 0,
            names: new Map(rounds.flat().map(item => [item.itemId, { name: item.name, quality: names.get(item.itemId)?.quality }])),
        });
    };

    const choose = (side: number) => {
        if (!game || !round || answered) return;
        const right = round[side].copper > round[1 - side].copper;
        const nextStreak = right ? streak + 1 : 0;
        setStreak(nextStreak);
        if (nextStreak > best) {
            setBest(nextStreak);
            writeBestStreak(nextStreak);
        }
        setGame({ ...game, chosen: side, score: game.score + (right ? 1 : 0) });
    };

    let announcement = '';
    let right = false;
    if (finished) announcement = fillTemplate(text.score, { score: game.score, rounds: roundsPerGame });
    else if (round && game?.chosen !== undefined) {
        const higher = round[0].copper > round[1].copper ? round[0] : round[1];
        const lower = higher === round[0] ? round[1] : round[0];
        right = round[game.chosen] === higher;
        announcement = fillTemplate(right ? text.right : text.wrong, {
            higher: higher.name, higherPrice: formatPrice(higher.copper), lower: lower.name, lowerPrice: formatPrice(lower.copper),
        });
    }

    const choice = (item: GameItem, side: number) => (
        <div key={item.itemId} className='price-game__choice'>
            <Button ref={side === 0 && !answered ? focusTarget : undefined} variant='outline' className='price-game__button'
                disabled={answered} onClick={() => choose(side)}>
                <ItemLabel itemId={item.itemId} names={game?.names} />
            </Button>
            {answered && round && (
                <div className='price-game__reveal'>
                    <strong>{formatPrice(item.copper)}</strong>
                    <FreshnessChip observedAt={item.observedAt} factType={item.factType} />
                    {item.copper > round[1 - side].copper && <span>✓ {text.higher}</span>}
                    {game?.chosen === side && <span>{text.chosen}</span>}
                </div>
            )}
        </div>
    );

    return (
        <div className='price-game'>
            {game && <p className='price-game__text'>{fillTemplate(text.streak, { streak, best })}</p>}
            {round && (
                <>
                    <h2 className='price-game__heading'>{fillTemplate(text.round, { round: game.index + 1, rounds: roundsPerGame })}</h2>
                    <p className='price-game__text'>{text.question}</p>
                    <div className='price-game__choices'>{round.map(choice)}</div>
                </>
            )}
            <p className='price-game__result' role='status' aria-live='polite'>
                {answered && <span aria-hidden='true'>{right ? '✓ ' : '✗ '}</span>}
                {announcement}
            </p>
            {round && answered && (
                <Button ref={focusTarget} className='price-game__action' onClick={() => setGame({ ...game, index: game.index + 1, chosen: undefined })}>
                    {game.index + 1 < roundsPerGame ? text.next : text.seeScore}
                </Button>
            )}
            {finished && <Button ref={focusTarget} className='price-game__action' onClick={start}>{text.again}</Button>}
            {!game && (
                <QueryState isReady={prices.isReady} isPerforming={prices.isPerforming} hasData={prices.hasData}
                    isAuthorized={prices.isAuthorized} isSuccess={prices.isSuccess}>
                    <p className='price-game__text'>{fillTemplate(text.streak, { streak, best })}</p>
                    {canPlay
                        ? <Button className='price-game__action' onClick={start}>{text.start}</Button>
                        : <>
                            <p role='status' className='price-game__text'>{fillTemplate(text.tooFew, { minimum: minimumItems, rounds: roundsPerGame, count: items.length })}</p>
                            <AtlasLinkButton to='/market?tab=sources' className='price-game__action'>{text.howToImport}</AtlasLinkButton>
                        </>}
                </QueryState>
            )}
        </div>
    );
};
