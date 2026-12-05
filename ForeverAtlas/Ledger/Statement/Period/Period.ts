// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies.
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import { LedgerCategoryTotal } from '../Statement';

export interface RealizedLedgerInPeriodParameters {
    workspaceId: Guid;
    startDate: string;
    endDate: string;
    timeZoneId: string;
}

export class RealizedLedgerInPeriod extends ObservableQueryFor<LedgerPeriod, RealizedLedgerInPeriodParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Ledger', 'Statement', 'Period');
    static readonly part = new PartIdentity('ForeverAtlas.Ledger.Statement.Period.LedgerPeriod', 'Ledger', 'Statement', 'Period');
    readonly route = '/api/ledger/statement/period/realized-ledger-in-period';
    readonly queryName = 'ForeverAtlas.Ledger.Statement.Period.LedgerPeriod.RealizedLedgerInPeriod';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: LedgerPeriod = {} as LedgerPeriod;

    constructor() {
        super(LedgerPeriod, false);
    }

    get requiredRequestParameters(): string[] {
        return ['workspaceId', 'startDate', 'endDate', 'timeZoneId'];
    }

    readonly parameterDescriptors: ParameterDescriptor[] = [
        new ParameterDescriptor('workspaceId', Guid, false),
        new ParameterDescriptor('startDate', String, false),
        new ParameterDescriptor('endDate', String, false),
        new ParameterDescriptor('timeZoneId', String, false),
    ];

    workspaceId!: Guid;
    startDate!: string;
    endDate!: string;
    timeZoneId!: string;

    static use(args: RealizedLedgerInPeriodParameters, sorting?: Sorting): [QueryResultWithState<LedgerPeriod>, SetSorting] {
        return useObservableQuery<LedgerPeriod, RealizedLedgerInPeriod, RealizedLedgerInPeriodParameters>(RealizedLedgerInPeriod, args, sorting);
    }
}

export class LedgerPeriod {
    @field(Number)
    netCopper?: number;
    @field(LedgerCategoryTotal, true)
    byCategory!: LedgerCategoryTotal[];
    @field(String)
    inputError?: string;
}
