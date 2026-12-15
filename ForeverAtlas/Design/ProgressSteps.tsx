// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { designText } from './designText';
import './Primitives.css';

/** done: finished; current: running now; pending: not started; fallback: finished, but with a substitute the player should know about. */
export type ProgressStepState = 'done' | 'current' | 'pending' | 'fallback';

export interface ProgressStep {
    key: string;
    label: string;
    state: ProgressStepState;
}

/** True once `pending` has held for `delayMs`; resets as soon as it ends, so quick answers never flash the list. */
export const useAfterDelay = (pending: boolean, delayMs = 1000) => {
    const [elapsed, setElapsed] = useState(false);
    useEffect(() => {
        if (!pending) { setElapsed(false); return; }
        const timer = setTimeout(() => setElapsed(true), delayMs);
        return () => clearTimeout(timer);
    }, [pending, delayMs]);
    return pending && elapsed;
};

/** Marks the first unfinished step current and the rest pending, from which steps have really finished. */
export const stepsFromProgress = (steps: readonly { key: string; label: string; finished: boolean; fallback?: boolean }[]): ProgressStep[] => {
    const firstOpen = steps.findIndex(step => !step.finished);
    return steps.map((step, index) => ({
        key: step.key,
        label: step.label,
        state: step.finished ? (step.fallback ? 'fallback' : 'done') : index === firstOpen ? 'current' : 'pending',
    }));
};

const marks: Record<ProgressStepState, string> = { done: '✓', fallback: '!', current: '…', pending: '○' };

/** Named steps of a slow answer. State is always spelled in text, never by the mark alone. Show it only for real, observed progress. */
export const ProgressSteps = ({ steps, label }: { steps: readonly ProgressStep[]; label?: string }) => {
    const { progress } = useTranslation(designText);
    const stateText: Record<ProgressStepState, string> = { done: progress.done, fallback: progress.fallback, current: progress.current, pending: progress.pending };
    return (
        <div role='status' aria-live='polite' className='atlas-progress-steps'>
            <p className='atlas-text-body atlas-text-secondary'>{label ?? progress.title}</p>
            <ol className='atlas-progress-steps__list'>
                {steps.map(step => (
                    <li key={step.key} className={`atlas-progress-steps__step atlas-progress-steps__step--${step.state}`} aria-current={step.state === 'current' ? 'step' : undefined}>
                        <span aria-hidden='true' className='atlas-progress-steps__mark'>{marks[step.state]}</span>
                        <span>{step.label}</span>
                        <span className='atlas-progress-steps__state'>({stateText[step.state]})</span>
                    </li>
                ))}
            </ol>
        </div>
    );
};
