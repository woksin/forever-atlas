// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { useLocation, useNavigate } from 'react-router-dom';
import { Box, Button, Tab, Tabs, Typography } from '@mui/material';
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
import { contentText } from './contentText';

/** Content intelligence: the verified timeline with audit and impact. */
export const ContentPage = () => {
    const { page } = useTranslation(contentText);
    const location = useLocation();
    const navigate = useNavigate();
    const [tab, setTab] = useState(location.pathname.startsWith('/content/review') ? 'review' : 'timeline');
    const changeTab = (value: string) => {
        setTab(value);
        navigate(value === 'review' ? '/content/review' : '/content');
    };
    const [openFact, setOpenFact] = useState<string>();
    const [facts] = Timeline.use();
    const [announcements] = AllAnnouncements.use();
    const fact = facts.data.find(f => f.id.toString() === openFact);

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography variant='h4' component='h1'>{page.title}</Typography>
            <Typography color='text.secondary'>{page.intro}</Typography>
            <Tabs value={tab} onChange={(_, value) => changeTab(value)} aria-label={page.sections}>
                <Tab value='timeline' label={page.timeline} />
                <Tab value='review' label={page.review} />
                <Tab value='forecasts' label={page.forecasts} />
                <Tab value='backtests' label={page.backtests} />
            </Tabs>
            {tab === 'timeline' && (
                <>
                <Box><Button variant='outlined' onClick={() => changeTab('review')}>{page.proposeCorrection}</Button></Box>
                <FixtureNotice />
                <LoadContentFixtureButton />
                <ContentTimeline onOpenFact={setOpenFact} />
                <ContentFactPanel fact={fact} />
                <ClientCalendar />
                <IngestAnnouncementForm />
                <ProposeFactForm announcements={announcements.data.map(a => ({ id: a.id.toString(), label: a.headlineKey }))} />
                </>
            )}
            {tab === 'review' && (
                <>
                <CorrectionReviewQueue />
                <ProposeCorrectionForm />
                </>
            )}
            {tab === 'forecasts' && <ForecastPanel />}
            {tab === 'backtests' && <BacktestPanel />}
        </Box>
    );
};
