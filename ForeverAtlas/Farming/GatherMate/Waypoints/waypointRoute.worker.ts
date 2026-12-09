// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { buildRoutePreview, type RouteRequest } from './waypointRoute';

self.onmessage = (event: MessageEvent<RouteRequest>) => {
    self.postMessage(buildRoutePreview(event.data));
};
