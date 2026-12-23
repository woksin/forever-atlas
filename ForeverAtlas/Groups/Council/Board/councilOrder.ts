import type { CouncilBoard, CouncilCandidate } from './CouncilBoard';
import { LootClause } from '../../LootRules/LootClause.ts';
import { LootTemplate } from '../../LootRules/LootTemplate.ts';
import { LootRole } from '../../LootRules/LootRole.ts';
import { UnreservedLoot } from '../../LootRules/UnreservedLoot.ts';

export interface CouncilInput { mainSpec?: boolean; reserved?: boolean; seat?: number; role?: LootRole; impact?: number }
export type CouncilInputs = Record<string, CouncilInput>;
type CriterionName = 'bis' | 'longevity' | 'upgrade' | 'attendance' | 'wins' | 'impact' | 'mainSpec' | 'reserved' | 'priority' | 'plusOne';
interface Criterion { name: CriterionName; value: (row: CouncilCandidate) => number | undefined }
export interface CouncilGroup { rows: CouncilCandidate[]; missing?: CriterionName }
export interface CouncilPerspective { clause: LootClause; leaders: CouncilCandidate[]; unknown: CouncilCandidate[] }

const council = (order: LootClause[], input: (row: CouncilCandidate) => CouncilInput): Criterion[] => order.flatMap<Criterion>(clause => {
    switch (clause) {
        case LootClause.raidImpact: return [{ name: 'impact', value: row => input(row).impact }];
        case LootClause.bestInSlot: return [{ name: 'bis', value: row => row.rank == null ? undefined : -row.rank },
            { name: 'longevity', value: row => row.horizon == null ? undefined : -row.horizon }];
        case LootClause.upgradeSize: return [{ name: 'upgrade', value: row => row.delta ?? -Infinity }];
        case LootClause.attendance: return [{ name: 'attendance', value: row => row.attendance?.filter(week => week.evidence === 'raidObserved').length }];
        case LootClause.recentWins: return [{ name: 'wins', value: row => -row.wins.length }];
        default: return [];
    }
});

const partition = (rows: CouncilCandidate[], criteria: Criterion[]): CouncilGroup[] => {
    const [criterion, ...rest] = criteria;
    if (!criterion || rows.length <= 1) return [{ rows }];
    const values = rows.map(row => ({ row, value: criterion.value(row) }));
    // Missing facts cannot be treated as low scores. Stop inside this tie group; unrelated groups can still sort.
    if (values.some(entry => entry.value === undefined)) return [{ rows, missing: criterion.name }];
    const groups = new Map<number, CouncilCandidate[]>();
    for (const { row, value } of values) {
        if (value !== undefined) groups.set(value, [...(groups.get(value) ?? []), row]);
    }
    return [...groups].sort(([left], [right]) => right - left).flatMap(([, group]) => partition(group, rest));
};

export const orderCouncil = (board: CouncilBoard, inputs: CouncilInputs): CouncilGroup[] => {
    const rows = board.candidates.filter(row => !row.status.expired);
    const input = (row: CouncilCandidate): CouncilInput => inputs[row.status.memberId.toString()] ?? {};
    const bool = (value: boolean | undefined) => value === undefined ? undefined : Number(value);
    const mainSpec: Criterion = { name: 'mainSpec', value: row => bool(input(row).mainSpec) };
    const rules = board.rules;
    switch (rules?.template) {
        case LootTemplate.council: return partition(rows, council(rules.criteria, input));
        case LootTemplate.mainSpecPlusOne: return partition(rows, [mainSpec]).flatMap(group => group.missing ? [group] :
            partition(group.rows, [{ name: 'plusOne', value: row => -row.plusOne }]));
        case LootTemplate.softReserve: return partition(rows, [{ name: 'reserved', value: row => bool(input(row).reserved) }])
            .flatMap(group => group.missing || !group.rows.length || input(group.rows[0]).reserved || rules.unreserved !== UnreservedLoot.mainSpecThenOffSpec
                ? [group] : partition(group.rows, [mainSpec]));
        case LootTemplate.priorityList: {
            const priority = rules.priorities.find(entry => entry.itemId === board.itemId)?.order;
            if (!priority) return [{ rows }];
            return partition(rows, [{ name: 'priority', value: row => {
                const { seat, role } = input(row);
                if ((seat === undefined && priority.some(entry => entry.seat > 0)) ||
                    (role === undefined && priority.some(entry => entry.role !== LootRole.none))) return undefined;
                const index = priority.findIndex(entry => (entry.seat > 0 && entry.seat === seat) || (entry.role !== LootRole.none && entry.role === role));
                return index === -1 ? -Infinity : -index;
            } }]);
        }
        default: return [{ rows }];
    }
};

/** Who leads under each agreed council criterion taken alone. Unknown values are listed, never ranked. */
export const councilPerspectives = (board: CouncilBoard, inputs: CouncilInputs): CouncilPerspective[] => {
    const rows = board.candidates.filter(row => !row.status.expired);
    if (board.rules?.template !== LootTemplate.council || rows.length < 2) return [];
    return board.rules.criteria.flatMap(clause => {
        const [first, ...rest] = council([clause], row => inputs[row.status.memberId.toString()] ?? {});
        if (!first) return [];
        const known = (row: CouncilCandidate, criterion: Criterion) => Number.isFinite(criterion.value(row));
        const best = (candidates: CouncilCandidate[], criterion: Criterion) => {
            const top = Math.max(...candidates.map(row => criterion.value(row) ?? -Infinity));
            return candidates.filter(row => criterion.value(row) === top);
        };
        const leaders = rest.reduce((tied, criterion) => tied.every(row => known(row, criterion)) ? best(tied, criterion) : tied,
            best(rows.filter(row => known(row, first)), first));
        return [{ clause, leaders, unknown: rows.filter(row => !known(row, first)) }];
    });
};

export const readCouncilItem = (input: string): number | undefined => {
    const text = input.trim();
    let candidate = text;
    if (!/^\d+$/.test(text)) {
        try {
            const url = new URL(text);
            if (!['https:', 'http:'].includes(url.protocol) || !['wowhead.com', 'www.wowhead.com'].includes(url.hostname) || url.username || url.password || url.port) return undefined;
            candidate = /(?:^|\/)item=(\d+)(?:\/|$)/.exec(url.pathname)?.[1] ?? url.searchParams.get('item') ?? '';
        } catch { return undefined; }
    }
    const item = Number(candidate);
    return /^\d+$/.test(candidate) && item > 0 && item <= 2147483647 ? item : undefined;
};
