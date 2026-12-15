// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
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
    children: ReactNode;
}

/** Renders loading, refused, failed and empty states apart from each other; children render only with data. */
export const QueryState = ({ isPerforming, isReady, hasData, isAuthorized, isSuccess, isEmpty, emptyMessage, emptyReason, emptyAction, emptySection, steps, children }: QueryStateProps) => {
    const { query } = useTranslation(designText);
    const loading = !isReady || (isPerforming && !hasData);
    const slow = useAfterDelay(loading && !!steps);
    if (!isAuthorized) return <div role='alert'><Message severity='warn' live={false}>{query.unauthorized}</Message></div>;
    if (!isSuccess && !isPerforming) return <Message severity='error'>{query.failure}</Message>;
    if (loading && slow && steps) return <ProgressSteps steps={steps} />;
    if (loading) return <span role='status' aria-live='polite'><ProgressSpinner className='atlas-query-spinner' aria-label={query.loading} /></span>;
    if (isEmpty && emptyReason) return <EmptyState reason={emptyReason} message={emptyMessage} action={emptyAction} section={emptySection} />;
    if (isEmpty) return <p role='status' className='atlas-text-body atlas-text-secondary'>{emptyMessage ?? query.empty}</p>;
    return <>{children}</>;
};
