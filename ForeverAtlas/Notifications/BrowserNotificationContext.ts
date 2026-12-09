// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { createContext } from 'react';
import type { useBrowserNotifications } from './useBrowserNotifications';

export const BrowserNotificationContext = createContext<ReturnType<typeof useBrowserNotifications> | null>(null);
