// Arc proxy with hand-written Journalator fields; replace by regenerating proxies.
import { ObservableQueryFor, QueryResultWithState } from '@cratis/arc/queries';
import { ObservableQueryWhen, useObservableQuery, useSuspenseObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import { CashDirection } from '../CashDirection';
import { LedgerCategory } from '../LedgerCategory';
import { LedgerOrigin } from '../LedgerOrigin';

export interface StatementForWorkspaceParameters {

    workspaceId: Guid;
    ruleset?: string;
}


export class StatementForWorkspace extends ObservableQueryFor<LedgerStatement, StatementForWorkspaceParameters> {
    static readonly sliceLocation: ArcSliceLocation = /*#__PURE__*/ new ArcSliceLocation('', 'Ledger', 'Statement');
    static readonly part: PartIdentity = /*#__PURE__*/ new PartIdentity('ForeverAtlas.Ledger.Statement.LedgerStatement', '', 'Ledger', 'Statement');
    readonly route: string = '/api/ledger/statement/statement-for-workspace';
    readonly queryName: string = 'ForeverAtlas.Ledger.Statement.LedgerStatement.StatementForWorkspace';
    readonly treatWarningsAsErrors: boolean = false;
    readonly roles: string[] = [];
    readonly defaultValue: LedgerStatement = {} as LedgerStatement;

    constructor() {
        super(LedgerStatement, false);
    }

    get requiredRequestParameters(): string[] {
        return [
            'workspaceId',
        ];
    }

    readonly parameterDescriptors: ParameterDescriptor[] = [
        new ParameterDescriptor('workspaceId', Guid, false),
        new ParameterDescriptor('ruleset', String, false),
    ];

    workspaceId!: Guid;
    ruleset?: string;


    static use(args?: StatementForWorkspaceParameters): [QueryResultWithState<LedgerStatement>] {
        const [result] = useObservableQuery<LedgerStatement, StatementForWorkspace, StatementForWorkspaceParameters>(StatementForWorkspace, args);
        return [result];
    }

    static useSuspense(args?: StatementForWorkspaceParameters): [QueryResultWithState<LedgerStatement>] {
        const [result] = useSuspenseObservableQuery<LedgerStatement, StatementForWorkspace, StatementForWorkspaceParameters>(StatementForWorkspace, args);
        return [result];
    }

    static when(condition: boolean): ObservableQueryWhen<StatementForWorkspace, LedgerStatement, StatementForWorkspaceParameters> {
        return new ObservableQueryWhen<StatementForWorkspace, LedgerStatement, StatementForWorkspaceParameters>(StatementForWorkspace, condition);
    }
}

export class LedgerCategoryTotal {
    @field(Number)
    category!: LedgerCategory;
    @field(Number)
    direction!: CashDirection;
    @field(Number)
    copper!: number;
    @field(Number)
    entries!: number;
}

export class LedgerLine {
    @field(String)
    key!: string;
    @field(Number)
    origin!: LedgerOrigin;
    @field(Guid)
    originId!: Guid;
    @field(Guid)
    characterId?: Guid;
    @field(Date)
    at!: Date;
    @field(Number)
    direction!: CashDirection;
    @field(Number)
    category!: LedgerCategory;
    @field(Number)
    signedCopper!: number;
    @field(String)
    description?: string;
    @field(String)
    aliasOrigin?: string;
    @field(Boolean)
    isSample!: boolean;
}

export class LedgerTotals {
    @field(Guid)
    characterId?: Guid;
    @field(Number)
    incomeCopper!: number;
    @field(Number)
    expenseCopper!: number;
    @field(Number)
    netCopper!: number;
    @field(Number)
    estimatedUnsoldLootCopper?: number;
}

export class JournalatorLedgerEvidence {
    @field(Guid) key!: Guid;
    @field(Guid) characterId!: Guid;
    @field(Date) at!: Date;
    @field(String) description!: string;
    @field(String) source!: string;
    @field(Number) signedCopper?: number;
    @field(String) reason!: string;
    @field(Number) reportedDepositCopper?: number;
    @field(Boolean) isVendorOverlap!: boolean;
    @field(Boolean) isUnmatchedVendorOverlap!: boolean;
}

export class LedgerStatement {
    @field(JournalatorLedgerEvidence, true) journalatorEvidence!: JournalatorLedgerEvidence[];
    @field(Number) totalJournalatorEvidence!: number;
    @field(Guid)
    workspaceId!: Guid;
    @field(LedgerTotals)
    account!: LedgerTotals;
    @field(LedgerTotals, true)
    perCharacter!: LedgerTotals[];
    @field(LedgerCategoryTotal, true)
    byCategory!: LedgerCategoryTotal[];
    @field(LedgerLine, true)
    lines!: LedgerLine[];
    @field(Number)
    totalLines!: number;
    @field(Number)
    unpricedLootLines!: number;
    @field(Boolean)
    containsSampleData!: boolean;
}
