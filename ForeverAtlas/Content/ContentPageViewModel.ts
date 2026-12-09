// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ContentAnnouncement, ContentTimelineEntry } from './Timeline/Listing/Listing';

export class ContentPageViewModel {
    private _openFactId: string | undefined = undefined;

    openFact(id: string) {
        this._openFactId = id;
    }

    findOpenFact(facts: readonly ContentTimelineEntry[]): ContentTimelineEntry | undefined {
        const id = this._openFactId;
        return facts.find(fact => fact.id.toString() === id);
    }

    announcementOptions(announcements: readonly ContentAnnouncement[]) {
        return announcements.map(announcement => ({ id: announcement.id.toString(), label: announcement.headlineKey }));
    }
}
