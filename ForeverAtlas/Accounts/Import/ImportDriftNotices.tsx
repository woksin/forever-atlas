// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { AdapterDriftNotice } from './AdapterDrift/AdapterDriftNotice';
import type { AdapterDriftFinding } from './AdapterDrift/Reporting/Reporting';
import { ClientChangeNotices } from './ClientChanges/ClientChangeNotices';

export const ImportDriftNotices = ({ finding, workspaceId }: { finding?: AdapterDriftFinding; workspaceId?: Guid | string }) => finding ? <>
    <ClientChangeNotices workspaceId={workspaceId} />
    <AdapterDriftNotice finding={finding} />
</> : null;
