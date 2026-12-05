// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { PlaceAttachmentKind } from './PlaceAttachmentKind';
import type { PlaceAttachment } from './PlaceAttachment';

export const attachmentKinds = {
    goal: PlaceAttachmentKind.goal,
    item: PlaceAttachmentKind.item,
    rare: PlaceAttachmentKind.rare,
    vendor: PlaceAttachmentKind.vendor,
    farmSpot: PlaceAttachmentKind.farmSpot,
} as const;

export type AttachmentType = keyof typeof attachmentKinds;

export const attachmentType = (kind?: PlaceAttachmentKind) =>
    (Object.keys(attachmentKinds) as AttachmentType[]).find(name => attachmentKinds[name] === kind);

export const placeNotesLink = (workspace: string, attachment?: PlaceAttachment) => {
    const params = new URLSearchParams({ workspace });
    const kind = attachmentType(attachment?.kind);
    if (kind && attachment) { params.set('kind', kind); params.set('key', attachment.key); }
    return `/farming/places?${params.toString()}`;
};

export const attachmentFrom = (params: URLSearchParams): PlaceAttachment | undefined => {
    const kind = params.get('kind');
    const key = params.get('key');
    if (!kind || !key || !Object.prototype.hasOwnProperty.call(attachmentKinds, kind)) return undefined;
    return { kind: attachmentKinds[kind as AttachmentType], key };
};

const attachmentKey = (key: string) => key.trim().replace(/\s+/g, ' ').toUpperCase();

export const sameAttachment = (left: PlaceAttachment | null | undefined, right: PlaceAttachment) =>
    left?.kind === right.kind && attachmentKey(left.key) === attachmentKey(right.key);
