// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { Link } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { scenarioText } from '../Forecasting/scenarioText';
import { AvailableSeries } from '../Forecasting/Baselines/Viewing/Viewing';
import { AllPriceBaskets } from '../Forecasting/Index/PriceBaskets/Listing/Listing';
import { InflationIndexPanel } from '../Forecasting/Index/PriceBaskets/InflationIndexPanel';
import { PriceBasketForm } from '../Forecasting/Index/PriceBaskets/PriceBasketForm';
import { LabeledDropdown } from '../Design/LabeledDropdown';
import { QueryState } from '../Design/QueryState';
import { MarketNavigation } from './Navigation/MarketNavigation';
import { MarketTab } from './Navigation/marketTabs';
import { useMarketFormat } from './useMarketFormat';
import './MarketPage.css';

/** Fixed-basket inflation index per market, with the basket definition and its versions. */
export const MarketIndexPage = () => {
    const { text: marketLabels } = useMarketFormat();
    const text = marketLabels.index;
    const { builtIn } = useTranslation(scenarioText);
    const [series] = AvailableSeries.use();
    const [baskets] = AllPriceBaskets.use();
    const [pick, setPick] = useState('');
    const [mode, setMode] = useState<'view' | 'define' | 'version'>('view');
    const list = [...baskets.data];
    const chosen = list.find(b => b.id.toString() === pick) ?? list[0];

    return (
        <div className='market-index-page'>
            <div className='market-index-page__header'>
                <h1 className='market-index-page__title'>{text.title}</h1>
                <Link to='/market'>{text.back}</Link>
            </div>
            <MarketNavigation current={MarketTab.Index}>
                <div className='market-page__stack'>
                    <p className='market-index-page__note'>
                        {text.intro}
                    </p>
                    <QueryState isReady={baskets.isReady && series.isReady} isPerforming={baskets.isPerforming || series.isPerforming} hasData={baskets.hasData && series.hasData} isAuthorized={baskets.isAuthorized && series.isAuthorized} isSuccess={baskets.isSuccess && series.isSuccess}>
                        <div className='market-index-page__controls'>
                            {list.length > 0 && (
                                <LabeledDropdown label={text.basket} value={chosen?.id.toString() ?? ''} width='240px'
                                    onChange={value => { setPick(value); setMode('view'); }}
                                    options={list.map(b => ({ value: b.id.toString(), label: b.isBuiltIn ? builtIn : b.name }))} />
                            )}
                            <Button variant='outline' size='small' onClick={() => setMode('define')}>{text.define}</Button>
                            {chosen && !chosen.isBuiltIn && <Button variant='outline' size='small' onClick={() => setMode('version')}>{text.newVersion}</Button>}
                        </div>
                        {mode === 'define' && <PriceBasketForm key='new' series={[...series.data]} onSaved={() => setMode('view')} />}
                        {mode === 'version' && chosen && !chosen.isBuiltIn && <PriceBasketForm key={`${chosen.id}-${chosen.latestVersion}`} series={[...series.data]} basket={chosen} onSaved={() => setMode('view')} />}
                        {mode === 'view' && (chosen
                            ? <InflationIndexPanel key={chosen.id.toString()} basket={chosen} series={[...series.data]} />
                            : <p className='market-index-page__note'>{text.none}</p>)}
                    </QueryState>
                </div>
            </MarketNavigation>
        </div>
    );
};
