// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, CircularProgress, Typography } from '@mui/material';
import { designText } from './designText';

export interface QueryStateProps {
    isPerforming: boolean;
    hasData: boolean;
    isAuthorized: boolean;
    isSuccess: boolean;
    emptyMessage?: ReactNode;
    isEmpty?: boolean;
    children: ReactNode;
}

/** Renders loading, refused, failed and empty states apart from each other; children render only with data. */
export const QueryState = ({ isPerforming, hasData, isAuthorized, isSuccess, isEmpty, emptyMessage, children }: QueryStateProps) => {
    const { query } = useTranslation(designText);
    if (!isAuthorized) return <Alert severity='warning'>{query.unauthorized}</Alert>;
    if (!isSuccess && !isPerforming) return <Alert severity='error'>{query.failure}</Alert>;
    if (isPerforming && !hasData) return <span role='status' aria-live='polite'><CircularProgress size={22} aria-label={query.loading} /></span>;
    if (isEmpty) return <Typography role='status' color='text.secondary'>{emptyMessage ?? query.empty}</Typography>;
    return <>{children}</>;
};
