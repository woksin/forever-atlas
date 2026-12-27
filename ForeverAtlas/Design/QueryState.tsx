// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useContext } from 'react';
import { ArcContext, useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Message, ProgressSpinner } from '@cratis/components/Display';
import { designText } from './designText';
import { DataSection } from './coverageReasons';
import { ProgressStep, ProgressSteps, useAfterDelay } from './ProgressSteps';
import { EmptyAction, EmptyReason, EmptyState } from './EmptyState';
import './Primitives.css';

export interface QueryStateProps {
    isPerforming: boolean;
    /** False until the first result arrives; a single-item query's default value is an empty object that `hasData` reports as data. */
    isReady: boolean;
    /** Bind explicitly: Arc query results expose this as a getter, which JSX spreads omit. */
    hasData: boolean;
    isAuthorized: boolean;
    isSuccess: boolean;
    emptyMessage?: ReactNode;
    isEmpty?: boolean;
    /** When set, the empty state explains why and offers one action instead of plain text. */
    emptyReason?: EmptyReason;
    emptyAction?: EmptyAction;
    /** The data section shown, for the central "fix this" action. */
    emptySection?: DataSection;
    /** Real, already-resolved progress of the pending answer; shown instead of the spinner once the wait passes about a second. */
    steps?: readonly ProgressStep[];
    /** Repeats a failed read. By default every query on the page is read again, which also closes unsaved forms, so it only runs on a click. */
    onRetry?: () => void;
    children: ReactNode;
}

/** The failure message with its Try again button, for views that tell their own states apart. */
export const QueryFailure = ({ onRetry }: Pick<QueryStateProps, 'onRetry'>) => {
    const { query } = useTranslation(designText);
    const { reconnectQueries } = useContext(ArcContext);
    const retry = onRetry ?? reconnectQueries;
    return <>
        <Message severity='error'>{query.failure}</Message>
        {retry && <div><Button type='button' variant='outline' onClick={() => retry()}>{query.retry}</Button></div>}
    </>;
};

/** Renders loading, refused, failed and empty states apart from each other; children render only with data. */
export const QueryState = ({ isPerforming, isReady, hasData, isAuthorized, isSuccess, isEmpty, emptyMessage, emptyReason, emptyAction, emptySection, steps, onRetry, children }: QueryStateProps) => {
    const { query } = useTranslation(designText);
    const loading = !isReady || (isPerforming && !hasData);
    const slow = useAfterDelay(loading && !!steps);
    if (!isAuthorized) return <div role='alert'><Message severity='warn' live={false}>{query.unauthorized}</Message></div>;
    if (!isSuccess && !isPerforming) return <QueryFailure onRetry={onRetry} />;
    if (loading && slow && steps) return <ProgressSteps steps={steps} />;
    if (loading) return <span role='status' aria-live='polite'><ProgressSpinner className='atlas-query-spinner' aria-label={query.loading} /></span>;
    if (isEmpty && emptyReason) return <EmptyState reason={emptyReason} message={emptyMessage} action={emptyAction} section={emptySection} />;
    if (isEmpty) return <p role='status' className='atlas-text-body atlas-text-secondary'>{emptyMessage ?? query.empty}</p>;
    return <>{children}</>;
};
