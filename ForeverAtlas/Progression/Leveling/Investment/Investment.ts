// Hand-written Arc proxy; replace on the next proxy generation.
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { ObservableQueryWhen, SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { ParameterDescriptor, PartIdentity, SliceLocation } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import { TrainingBudget } from '../../Training/Assistant/Assistant';

export class InvestmentOption {
    @field(String)
    kind!: string;
    @field(String)
    name?: string | null;
    @field(String)
    rank?: string | null;
    @field(Number)
    itemId?: number | null;
    @field(Number)
    costCopper?: number | null;
    @field(String)
    evidence!: string;
    @field(Date)
    observedAt?: Date | null;
    @field(Number)
    benefit?: number | null;
    @field(Boolean)
    covered?: boolean | null;
    @field(Number)
    replaceDays?: number | null;
    @field(String)
    verdict!: string;
}

export class LevelingInvestment {
    @field(Boolean)
    isDemo!: boolean;
    @field(TrainingBudget)
    budget!: TrainingBudget;
    @field(Number)
    lowNetCopperPerDay?: number | null;
    @field(Number)
    highNetCopperPerDay?: number | null;
    @field(InvestmentOption, true)
    options!: InvestmentOption[];
}

export interface LevelingInvestmentForCharacterParameters {
    workspaceId: Guid;
    characterId: Guid;
    horizonDays: number;
}

export class LevelingInvestmentForCharacter extends ObservableQueryFor<LevelingInvestment[], LevelingInvestmentForCharacterParameters> {
    static readonly sliceLocation = new SliceLocation('Progression', 'Leveling', 'Investment');
    static readonly part = new PartIdentity('ForeverAtlas.Progression.Leveling.Investment.LevelingInvestment', 'Progression', 'Leveling', 'Investment');
    readonly route = '/api/progression/leveling/investment/leveling-investment-for-character';
    readonly queryName = 'ForeverAtlas.Progression.Leveling.Investment.LevelingInvestment.LevelingInvestmentForCharacter';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: LevelingInvestment[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false), new ParameterDescriptor('characterId', Guid, false), new ParameterDescriptor('horizonDays', Number, false)];
    readonly requiredRequestParameters = ['workspaceId', 'characterId', 'horizonDays'];
    workspaceId!: Guid;
    characterId!: Guid;
    horizonDays!: number;

    constructor() {
        super(LevelingInvestment, true);
    }

    static use(args?: LevelingInvestmentForCharacterParameters, sorting?: Sorting): [QueryResultWithState<LevelingInvestment[]>, SetSorting] {
        return useObservableQuery<LevelingInvestment[], LevelingInvestmentForCharacter, LevelingInvestmentForCharacterParameters>(LevelingInvestmentForCharacter, args, sorting);
    }

    static when(condition: boolean): ObservableQueryWhen<LevelingInvestmentForCharacter, LevelingInvestment[], LevelingInvestmentForCharacterParameters> {
        return new ObservableQueryWhen<LevelingInvestmentForCharacter, LevelingInvestment[], LevelingInvestmentForCharacterParameters>(LevelingInvestmentForCharacter, condition);
    }
}
