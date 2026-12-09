// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { useLocation, useNavigate } from 'react-router-dom';
import { AtlasLink } from '../Design/AtlasLink';
import { useAccessibility } from '../Design/AccessibilityContext';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { readTourPreferences, tourStartParameter, tourSteps, writeTourPreferences } from './tourState';
import { tourText } from './tourText';
import './GuidedTour.css';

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

    const index = (phase as { index: number }).index;

    return (
        <Surface
            role='dialog'
            aria-label={text.dialogLabel}
            className='guided-tour atlas-no-print'
            data-reduce-motion={resolved.reduceMotion}
        >
            {step ? (
                <>
                    <span className='guided-tour__caption'>
                        {text.stepOf.replace('{current}', String(index + 1)).replace('{total}', String(tourSteps.length))}
                    </span>
                    <h2 className='guided-tour__title'>{text.steps[step.key].title}</h2>
                    <p className='guided-tour__body' aria-live='polite'>{text.steps[step.key].body}</p>
                    <AtlasLink to='/glossary' className='guided-tour__link'>{text.glossaryLink}</AtlasLink>
                    <div className='guided-tour__actions'>
                        <Button size='small' variant='ghost' disabled={index === 0} onClick={() => goTo(index - 1)} label={text.back} />
                        {last
                            ? <Button size='small' onClick={() => setPhase({ kind: 'idle' })} label={text.finish} />
                            : <Button size='small' onClick={() => goTo(index + 1)} label={text.next} />}
                        <Button size='small' variant='ghost' onClick={() => setPhase({ kind: 'idle' })} label={text.stop} />
                        <Button size='small' variant='ghost' onClick={dismissForever} label={text.dontShowAgain} />
                    </div>
                </>
            ) : (
                <>
                    <h2 className='guided-tour__title'>{text.offerTitle}</h2>
                    <p className='guided-tour__body'>{text.offerBody}</p>
                    <div className='guided-tour__actions'>
                        <Button size='small' onClick={() => goTo(0)} label={text.start} />
                        <Button size='small' variant='ghost' onClick={() => setPhase({ kind: 'idle' })} label={text.notNow} />
                        <Button size='small' variant='ghost' onClick={dismissForever} label={text.dontShowAgain} />
                    </div>
                </>
            )}
        </Surface>
    );
};
