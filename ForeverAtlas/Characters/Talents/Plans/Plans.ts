// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies.
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export class PlannedTalent {
    @field(Number)
    treeIndex!: number;
    @field(String)
    treeName?: string;
    @field(Number)
    index!: number;
    @field(String)
    name!: string;
    @field(Number)
    tier!: number;
    @field(Number)
    column!: number;
    @field(Number)
    rank!: number;
    @field(Number)
    maxRank!: number;
}

export class TalentBuild {
    @field(Guid)
    id!: Guid;
    @field(String)
    name!: string;
    @field(PlannedTalent, true)
    talents!: PlannedTalent[];
}

export class CharacterTalentPlans {
    @field(Guid)
    id!: Guid;
    @field(Guid)
    workspaceId!: Guid;
    @field(TalentBuild, true)
    builds!: TalentBuild[];
    @field(Guid)
    targetBuildId?: Guid;
}

interface TalentPlansForCharacterParameters {
    workspaceId: Guid;
    characterId: Guid;
}

export class TalentPlansForCharacter extends ObservableQueryFor<CharacterTalentPlans[], TalentPlansForCharacterParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Characters', 'Talents', 'Plans');
    static readonly part = new PartIdentity('ForeverAtlas.Characters.Talents.Plans.CharacterTalentPlans', 'Characters', 'Talents', 'Plans');
    readonly route = '/api/characters/talents/plans/talent-plans-for-character';
    readonly queryName = 'ForeverAtlas.Characters.Talents.Plans.CharacterTalentPlans.TalentPlansForCharacter';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: CharacterTalentPlans[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false), new ParameterDescriptor('characterId', Guid, false)];

    workspaceId!: Guid;
    characterId!: Guid;

    constructor() { super(CharacterTalentPlans, true); }

    get requiredRequestParameters(): string[] { return ['workspaceId', 'characterId']; }

    static use(args: TalentPlansForCharacterParameters, sorting?: Sorting): [QueryResultWithState<CharacterTalentPlans[]>, SetSorting] {
        return useObservableQuery<CharacterTalentPlans[], TalentPlansForCharacter, TalentPlansForCharacterParameters>(TalentPlansForCharacter, args, sorting);
    }
}
