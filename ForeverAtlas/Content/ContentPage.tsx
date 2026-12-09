// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, Tabs } from '@cratis/components/Common';
import { useLocation, useNavigate } from 'react-router-dom';
import { ClientCalendar } from './Timeline/ClientCalendar/ClientCalendar';
import { ContentTimeline } from './Timeline/Listing/ContentTimeline';
import { Timeline, AllAnnouncements } from './Timeline/Listing/Listing';
import { IngestAnnouncementForm } from './Timeline/Ingesting/IngestAnnouncementForm';
import { ProposeFactForm } from './Facts/Proposing/ProposeFactForm';
import { LoadContentFixtureButton } from './Fixture/Loading/LoadContentFixtureButton';
import { ForecastPanel } from '../Forecasting/Baselines/Viewing/ForecastPanel';
import { BacktestPanel } from '../Forecasting/Backtests/BacktestPanel';
import { CorrectionReviewQueue } from './Corrections/KnowledgeCorrections/CorrectionReviewQueue';
import { ProposeCorrectionForm } from './Corrections/KnowledgeCorrections/ProposeCorrectionForm';
import { ContentFactPanel, FixtureNotice } from './ContentFactPanel';
import { ContentPageViewModel } from './ContentPageViewModel';
import { ContentTab } from './ContentTab';
import { contentText } from './contentText';
import './ContentPage.css';

interface ContentPageViewProps {
    tab: ContentTab;
    changeTab: (tab: ContentTab) => void;
}

const ContentPageView = withViewModel<ContentPageViewModel, ContentPageViewProps>(ContentPageViewModel, ({ viewModel, props: { tab, changeTab } }) => {
    const { page } = useTranslation(contentText);
    const [facts] = Timeline.use();
    const [announcements] = AllAnnouncements.use();
    const fact = viewModel.findOpenFact(facts.data);

    return (
        <div className='content-page'>
            <h1 className='content-page__title'>{page.title}</h1>
            <p className='content-page__intro'>{page.intro}</p>
            <Tabs value={tab} onChange={value => changeTab(value as ContentTab)} aria-label={page.sections} tabs={[
                {
                    id: ContentTab.Timeline, label: page.timeline, content: tab === ContentTab.Timeline && (
                        <>
                            <div>
                                <Button type='button' variant='outline' tone='accent' onClick={() => changeTab(ContentTab.Review)} label={page.proposeCorrection} />
                            </div>
                            <FixtureNotice />
                            <LoadContentFixtureButton />
                            <ContentTimeline onOpenFact={id => viewModel.openFact(id)} />
                            <ContentFactPanel fact={fact} />
                            <ClientCalendar />
                            <IngestAnnouncementForm />
                            <ProposeFactForm announcements={viewModel.announcementOptions(announcements.data)} />
                        </>
                    ),
                },
                {
                    id: ContentTab.Review, label: page.review, content: tab === ContentTab.Review && (
                        <>
                            <CorrectionReviewQueue />
                            <ProposeCorrectionForm />
                        </>
                    ),
                },
                { id: ContentTab.Forecasts, label: page.forecasts, content: tab === ContentTab.Forecasts && <ForecastPanel /> },
                { id: ContentTab.Backtests, label: page.backtests, content: tab === ContentTab.Backtests && <BacktestPanel /> },
            ]} />
        </div>
    );
});

/** Content intelligence: the verified timeline with audit and impact. */
export const ContentPage = () => {
    const location = useLocation();
    const navigate = useNavigate();
    const [tab, setTab] = useState<ContentTab>(location.pathname.startsWith('/content/review') ? ContentTab.Review : ContentTab.Timeline);
    const changeTab = (value: ContentTab) => {
        setTab(value);
        navigate(value === ContentTab.Review ? '/content/review' : '/content');
    };

    return <ContentPageView tab={tab} changeTab={changeTab} />;
};
