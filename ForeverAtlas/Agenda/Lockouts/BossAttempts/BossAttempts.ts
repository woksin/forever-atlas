// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies (not generated in this change).
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { ObservableQueryWhen, SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export interface BossAttemptsForCharacterParameters {
    workspaceId: Guid;
    characterId: Guid;
}

export class BossAttemptsForCharacter extends ObservableQueryFor<BossAttemptRecord[], BossAttemptsForCharacterParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Agenda', 'Lockouts', 'BossAttempts');
    static readonly part = new PartIdentity('ForeverAtlas.Agenda.Lockouts.BossAttempts.BossAttemptRecord', 'Agenda', 'Lockouts', 'BossAttempts');
    readonly route = '/api/agenda/lockouts/boss-attempts/boss-attempts-for-character';
    readonly queryName = 'ForeverAtlas.Agenda.Lockouts.BossAttempts.BossAttemptRecord.BossAttemptsForCharacter';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: BossAttemptRecord[] = [];
    readonly parameterDescriptors = [
        new ParameterDescriptor('workspaceId', Guid, false),
        new ParameterDescriptor('characterId', Guid, false),
    ];

    workspaceId!: Guid;
    characterId!: Guid;

    constructor() { super(BossAttemptRecord, true); }

    get requiredRequestParameters(): string[] { return ['workspaceId', 'characterId']; }

    static use(args?: BossAttemptsForCharacterParameters, sorting?: Sorting): [QueryResultWithState<BossAttemptRecord[]>, SetSorting] {
        return useObservableQuery<BossAttemptRecord[], BossAttemptsForCharacter, BossAttemptsForCharacterParameters>(BossAttemptsForCharacter, args, sorting);
    }

    static when(condition: boolean): ObservableQueryWhen<BossAttemptsForCharacter, BossAttemptRecord[], BossAttemptsForCharacterParameters> {
        return new ObservableQueryWhen<BossAttemptsForCharacter, BossAttemptRecord[], BossAttemptsForCharacterParameters>(BossAttemptsForCharacter, condition);
    }
}

export class BossAttemptRow {
    @field(String)
    instance?: string;
    @field(String)
    boss!: string;
    @field(String)
    difficulty!: string;
    @field(Number)
    kills?: number;
    @field(Number)
    wipes?: number;
    @field(Number)
    bestSeconds?: number;
    @field(Number)
    lastSeconds?: number;
}

export class BossAttemptSnapshot {
    @field(String)
    layout!: string;
    @field(Date)
    fileModifiedAt!: Date;
    @field(BossAttemptRow, true)
    rows!: BossAttemptRow[];
}

export class BossAttemptRecord {
    @field(Guid)
    id!: Guid;
    @field(Guid)
    workspaceId!: Guid;
    @field(BossAttemptSnapshot)
    dbm?: BossAttemptSnapshot;
    @field(BossAttemptSnapshot)
    bigWigs?: BossAttemptSnapshot;
}
