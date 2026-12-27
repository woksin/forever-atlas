// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Navigate, useLocation } from 'react-router-dom';

const groupsPath = '/groups';

/** Opens the first group page, keeping the query so a linked workspace stays selected. */
export const GroupsIndex = () => {
    const { search } = useLocation();
    return <Navigate to={{ pathname: `${groupsPath}/loot-rules`, search }} replace />;
};
