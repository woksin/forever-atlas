// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, CircularProgress, Typography } from '@mui/material';
import { designText } from './designText';
import { DataSection } from './coverageReasons';
import { EmptyAction, EmptyReason, EmptyState } from './EmptyState';

export interface QueryStateProps {
    isPerforming: boolean;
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
    children: ReactNode;
}

/** Renders loading, refused, failed and empty states apart from each other; children render only with data. */
export const QueryState = ({ isPerforming, hasData, isAuthorized, isSuccess, isEmpty, emptyMessage, emptyReason, emptyAction, emptySection, children }: QueryStateProps) => {
    const { query } = useTranslation(designText);
    if (!isAuthorized) return <Alert severity='warning'>{query.unauthorized}</Alert>;
    if (!isSuccess && !isPerforming) return <Alert severity='error'>{query.failure}</Alert>;
    if (isPerforming && !hasData) return <span role='status' aria-live='polite'><CircularProgress size={22} aria-label={query.loading} /></span>;
    if (isEmpty && emptyReason) return <EmptyState reason={emptyReason} message={emptyMessage} action={emptyAction} section={emptySection} />;
    if (isEmpty) return <Typography role='status' color='text.secondary'>{emptyMessage ?? query.empty}</Typography>;
    return <>{children}</>;
};
