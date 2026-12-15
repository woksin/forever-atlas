// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export interface MarkdownExportEntry {
    /** Unique within the workspace across all sources. */
    id: string;
    group: { id: string; title: string };
    title: string;
    isPrivate?: boolean;
    date?: string;
    details?: readonly string[];
    body?: string;
    steps?: readonly string[];
}
