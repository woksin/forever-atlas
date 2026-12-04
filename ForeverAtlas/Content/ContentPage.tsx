// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Box, Tab, Tabs, Typography } from '@mui/material';
import { ContentTimeline } from './Timeline/Listing/ContentTimeline';
import { Timeline, AllAnnouncements } from './Timeline/Listing/Listing';
import { IngestAnnouncementForm } from './Timeline/Ingesting/IngestAnnouncementForm';
import { ProposeFactForm } from './Facts/Proposing/ProposeFactForm';
import { LoadContentFixtureButton } from './Fixture/Loading/LoadContentFixtureButton';
import { ForecastPanel } from '../Forecasting/Baselines/Viewing/ForecastPanel';
import { BacktestPanel } from '../Forecasting/Backtests/BacktestPanel';
import { ContentFactPanel, FixtureNotice } from './ContentFactPanel';

/** Content intelligence: the verified timeline with audit and impact. */
export const ContentPage = () => {
    const [tab, setTab] = useState('timeline');
    const [openFact, setOpenFact] = useState<string>();
    const [facts] = Timeline.use();
    const [announcements] = AllAnnouncements.use();
    const fact = facts.data.find(f => f.id.toString() === openFact);

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography variant='h4' component='h1'>Content</Typography>
            <Typography color='text.secondary'>Patch and release facts with source, status and audit. Only verified facts drive plans and forecasts.</Typography>
            <Tabs value={tab} onChange={(_, value) => setTab(value)} aria-label='Content sections'>
                <Tab value='timeline' label='Timeline' />
                <Tab value='forecasts' label='Forecasts' />
                <Tab value='backtests' label='Backtests' />
            </Tabs>
            {tab === 'timeline' && (
                <>
                <FixtureNotice />
                <LoadContentFixtureButton />
                <ContentTimeline onOpenFact={setOpenFact} />
                <ContentFactPanel fact={fact} />
                <IngestAnnouncementForm />
                <ProposeFactForm announcements={announcements.data.map(a => ({ id: a.id.toString(), label: a.headlineKey }))} />
                </>
            )}
            {tab === 'forecasts' && <ForecastPanel />}
            {tab === 'backtests' && <BacktestPanel />}
        </Box>
    );
};
