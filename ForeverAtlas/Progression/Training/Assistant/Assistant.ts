// Hand-written Arc proxy; replace on the next proxy generation.
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { ObservableQueryWhen, SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { ParameterDescriptor, PartIdentity, SliceLocation } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export class TrainingBudget {
    @field(Number)
    walletCopper?: number | null;
    @field(Number)
    reserveCopper?: number | null;
    @field(Number)
    spendableCopper?: number | null;
    @field(Date)
    observedAt?: Date | null;
}

export class TrainerListing {
    @field(String)
    name!: string;
    @field(String)
    rank?: string | null;
    @field(String)
    state?: string | null;
    @field(Number)
    requiredLevel?: number | null;
    @field(Number)
    costCopper?: number | null;
    @field(Date)
    observedAt!: Date;
    @field(Boolean)
    isRiding!: boolean;
    @field(Boolean)
    canTrainNow?: boolean | null;
    @field(Boolean)
    covered?: boolean | null;
}

export class TrainingAssistant {
    @field(Number)
    level?: number | null;
    @field(Boolean)
    isDemo!: boolean;
    @field(TrainingBudget)
    budget!: TrainingBudget;
    @field(TrainerListing, true)
    services!: TrainerListing[];
    @field(Number)
    trainingCostCopper?: number | null;
    @field(Boolean)
    trainingCovered?: boolean | null;
    @field(Number)
    nextTrainingLevel?: number | null;
}

export interface TrainingAssistantForCharacterParameters {
    workspaceId: Guid;
    characterId: Guid;
}

export class TrainingAssistantForCharacter extends ObservableQueryFor<TrainingAssistant[], TrainingAssistantForCharacterParameters> {
    static readonly sliceLocation = new SliceLocation('Progression', 'Training', 'Assistant');
    static readonly part = new PartIdentity('ForeverAtlas.Progression.Training.Assistant.TrainingAssistant', 'Progression', 'Training', 'Assistant');
    readonly route = '/api/progression/training/assistant/training-assistant-for-character';
    readonly queryName = 'ForeverAtlas.Progression.Training.Assistant.TrainingAssistant.TrainingAssistantForCharacter';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: TrainingAssistant[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false), new ParameterDescriptor('characterId', Guid, false)];
    readonly requiredRequestParameters = ['workspaceId', 'characterId'];
    workspaceId!: Guid;
    characterId!: Guid;

    constructor() {
        super(TrainingAssistant, true);
    }

    static use(args?: TrainingAssistantForCharacterParameters, sorting?: Sorting): [QueryResultWithState<TrainingAssistant[]>, SetSorting] {
        return useObservableQuery<TrainingAssistant[], TrainingAssistantForCharacter, TrainingAssistantForCharacterParameters>(TrainingAssistantForCharacter, args, sorting);
    }

    static when(condition: boolean): ObservableQueryWhen<TrainingAssistantForCharacter, TrainingAssistant[], TrainingAssistantForCharacterParameters> {
        return new ObservableQueryWhen<TrainingAssistantForCharacter, TrainingAssistant[], TrainingAssistantForCharacterParameters>(TrainingAssistantForCharacter, condition);
    }
}
