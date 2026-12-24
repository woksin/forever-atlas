import type { CouncilWantedItem } from './Wanted/Wanted';

/** Most wanted first, then by the item name the reader sees. Nothing a member reported affects the order. */
export const orderWanted = (items: readonly CouncilWantedItem[], nameOf: (itemId: number) => string, locale?: string): CouncilWantedItem[] =>
    [...items].sort((left, right) => right.members.length - left.members.length ||
        nameOf(left.itemId).localeCompare(nameOf(right.itemId), locale) || left.itemId - right.itemId);
