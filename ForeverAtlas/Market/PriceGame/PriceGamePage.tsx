// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Message } from '@cratis/components/Display';
import { AtlasLink } from '../../Design/AtlasLink';
import { EmptyState } from '../../Design/EmptyState';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { MarketSelector } from '../MarketSelector';
import { MarketNavigation } from '../Navigation/MarketNavigation';
import { MarketTab } from '../Navigation/marketTabs';
import '../MarketPage.css';
import { useMarketFormat } from '../useMarketFormat';
import { useSelectedMarket } from '../useSelectedMarket';
import { PriceGame } from './PriceGame';
import { priceGameText } from './priceGameText';
import './PriceGamePage.css';

/** A small game on the player's own scan prices: which of two items was asked for more. Nothing is sent or stored on the server. */
export const PriceGamePage = () => {
    const text = useTranslation(priceGameText);
    const { text: marketLabels } = useMarketFormat();
    const { selected: workspace, isLoading: workspaceLoading } = useSelectedWorkspace();
    const { markets, selected: market, select, isLoading, isFailed } = useSelectedMarket();

    return (
        <section className='price-game-page'>
            <div className='price-game-page__header'>
                <h1 className='price-game-page__title'>{text.title}</h1>
                <AtlasLink to='/market' className='price-game-page__back'>{text.back}</AtlasLink>
                {markets.length > 0 && <MarketSelector markets={markets} selected={market} onSelect={select} />}
            </div>
            <MarketNavigation current={MarketTab.HigherOrLower}>
                <div className='price-game'>
                    <p className='price-game__text'>{text.intro}</p>
                    <p className='price-game__text'>{text.caveat}</p>
                    {isFailed && <div role='alert'><Message severity='error' text={marketLabels.page.marketsFailed} live={false} /></div>}
                    {!workspaceLoading && !workspace && <EmptyState reason='noImport' section='market' message={text.selectWorkspace} />}
                    {workspace && !isLoading && !isFailed && !market && (
                        <EmptyState reason='noImport' section='market' message={text.noMarket} action={{ label: text.howToImport, to: '/market?tab=sources#source-auctionator-scan' }} />
                    )}
                    {workspace && market && <PriceGame key={`${workspace.id}:${market.key}`} workspaceId={workspace.id} marketKey={market.key} />}
                </div>
            </MarketNavigation>
        </section>
    );
};
