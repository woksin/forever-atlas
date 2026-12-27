// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { councilReadiness } from '../Council/Board/councilReadiness.ts';
import type { CouncilBoard } from '../Council/Board/CouncilBoard';
import type { RaidNightPollRow } from '../NightPicker/Listing/Listing';
import type { SplitListRow } from '../Splits/Statement/SplitQueries';
import type { SupplyDriveRow } from '../SupplyDrives/Listing/Listing';

export type NightSummary = { kind: 'chosen'; night: string } | { kind: 'open' } | { kind: 'none' };

export type SupplySummary =
    | { kind: 'open'; name: string; count: number }
    | { kind: 'covered'; name: string }
    | { kind: 'empty'; name: string }
    | { kind: 'none' };

const calendarDay = (now: Date) =>
    `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;

/** The coming chosen night, or whether a poll still waits for a choice. Polls arrive newest first; today is the player's own day. */
export const nightSummary = (polls: readonly Pick<RaidNightPollRow, 'chosenDate' | 'dates'>[], now: Date): NightSummary => {
    const today = calendarDay(now);
    const [night] = polls.flatMap(poll => poll.chosenDate ? [poll.chosenDate.toString()] : []).filter(date => date >= today).sort();
    if (night) return { kind: 'chosen', night };
    const open = polls.some(poll => !poll.chosenDate && poll.dates.some(row => row.date.toString() >= today));
    return { kind: open ? 'open' : 'none' };
};

/** The first open drive; the server sorts open drives by date. */
export const supplySummary = (drives: readonly Pick<SupplyDriveRow, 'name' | 'closed' | 'lines'>[]): SupplySummary => {
    const drive = drives.find(row => !row.closed);
    if (!drive) return { kind: 'none' };
    const { name, lines } = drive;
    if (lines.length === 0) return { kind: 'empty', name };
    const count = lines.filter(line => line.totals.open > 0).length;
    return count > 0 ? { kind: 'open', name, count } : { kind: 'covered', name };
};

/** A profile that expires soon still counts, as on the council page. */
export const profileSummary = (board: Pick<CouncilBoard, 'members' | 'profiles'>, now: Date) => {
    const { expiring, current } = councilReadiness(board, now);
    return { ready: expiring.length + current.length, total: board.members.length };
};

export const openSplitCount = (splits: readonly Pick<SplitListRow, 'closed' | 'isSample'>[]): number =>
    splits.filter(split => !split.closed && !split.isSample).length;
