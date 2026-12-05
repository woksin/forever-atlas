// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, Button, Fade, Link, Paper, Typography } from '@mui/material';
import { Link as RouterLink, useLocation, useNavigate } from 'react-router-dom';
import { useAccessibility } from '../Design/AccessibilityContext';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { readTourPreferences, tourStartParameter, tourSteps, writeTourPreferences } from './tourState';
import { tourText } from './tourText';

type Phase = { kind: 'idle' } | { kind: 'offer' } | { kind: 'step'; index: number };

/**
 * First-run tour of the labelled demo workspace. Offered once on the demo workspace, and replayed
 * from Settings with `?tour=1`. It never runs on a workspace holding real values.
 */
export const GuidedTour = () => {
    const text = useTranslation(tourText);
    const { resolved } = useAccessibility();
    const { selected } = useSelectedWorkspace();
    const navigate = useNavigate();
    const { search, pathname } = useLocation();
    const [phase, setPhase] = useState<Phase>({ kind: 'idle' });
    const isDemo = selected?.isDemo === true;

    useEffect(() => {
        if (!selected) return;
        const requested = new URLSearchParams(search).has(tourStartParameter);
        if (requested) {
            // Strip the parameter so a reload does not restart the tour.
            navigate({ pathname, search: '' }, { replace: true });
            if (isDemo) {
                setPhase({ kind: 'step', index: 0 });
                navigate(tourSteps[0].path);
            }
            return;
        }
        if (phase.kind === 'idle' && isDemo) {
            const preferences = readTourPreferences();
            if (!preferences.offered && !preferences.dismissed) {
                writeTourPreferences({ ...preferences, offered: true });
                setPhase({ kind: 'offer' });
            }
        }
    }, [selected, isDemo, search, pathname, navigate, phase.kind]);

    // Leaving the demo workspace ends the tour, so no step ever describes real values.
    useEffect(() => {
        if (selected && !isDemo && phase.kind !== 'idle') setPhase({ kind: 'idle' });
    }, [selected, isDemo, phase.kind]);

    if (phase.kind === 'idle') return null;

    const dismissForever = () => {
        writeTourPreferences({ offered: true, dismissed: true });
        setPhase({ kind: 'idle' });
    };
    const goTo = (index: number) => {
        setPhase({ kind: 'step', index });
        navigate(tourSteps[index].path);
    };
    const step = phase.kind === 'step' ? tourSteps[phase.index] : undefined;
    const last = phase.kind === 'step' && phase.index === tourSteps.length - 1;

    return (
        <Fade in appear={!resolved.reduceMotion} timeout={resolved.reduceMotion ? 0 : 200}>
            <Paper
                role='dialog'
                aria-label={text.dialogLabel}
                elevation={8}
                className='atlas-no-print'
                sx={{ position: 'fixed', right: { xs: 8, sm: 24 }, bottom: { xs: 88, sm: 24 }, left: { xs: 8, sm: 'auto' }, width: { sm: 380 }, p: 2, zIndex: 1300 }}
            >
                {step ? (
                    <>
                        <Typography variant='caption' color='text.secondary'>
                            {text.stepOf.replace('{current}', String((phase as { index: number }).index + 1)).replace('{total}', String(tourSteps.length))}
                        </Typography>
                        <Typography variant='h2' component='h2' sx={{ fontSize: 16, mb: 0.5 }}>{text.steps[step.key].title}</Typography>
                        <Typography variant='body2' aria-live='polite'>{text.steps[step.key].body}</Typography>
                        <Link component={RouterLink} to='/glossary' variant='body2' sx={{ display: 'inline-block', mt: 1 }}>{text.glossaryLink}</Link>
                        <Box sx={{ display: 'flex', gap: 1, mt: 2, flexWrap: 'wrap' }}>
                            <Button size='small' disabled={(phase as { index: number }).index === 0} onClick={() => goTo((phase as { index: number }).index - 1)}>{text.back}</Button>
                            {last
                                ? <Button size='small' variant='contained' onClick={() => setPhase({ kind: 'idle' })}>{text.finish}</Button>
                                : <Button size='small' variant='contained' onClick={() => goTo((phase as { index: number }).index + 1)}>{text.next}</Button>}
                            <Button size='small' onClick={() => setPhase({ kind: 'idle' })}>{text.stop}</Button>
                            <Button size='small' onClick={dismissForever}>{text.dontShowAgain}</Button>
                        </Box>
                    </>
                ) : (
                    <>
                        <Typography variant='h2' component='h2' sx={{ fontSize: 16, mb: 0.5 }}>{text.offerTitle}</Typography>
                        <Typography variant='body2'>{text.offerBody}</Typography>
                        <Box sx={{ display: 'flex', gap: 1, mt: 2, flexWrap: 'wrap' }}>
                            <Button size='small' variant='contained' onClick={() => goTo(0)}>{text.start}</Button>
                            <Button size='small' onClick={() => setPhase({ kind: 'idle' })}>{text.notNow}</Button>
                            <Button size='small' onClick={dismissForever}>{text.dontShowAgain}</Button>
                        </Box>
                    </>
                )}
            </Paper>
        </Fade>
    );
};
