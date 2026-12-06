import { QueryFor } from '@cratis/arc/queries';
import { useQuery } from '@cratis/arc.react/queries';
import { SliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import { ExportedActiveBuffs, ExportedPersonalWorldBuffs } from './BuffEvidence';

class CharacterPreparation {
    @field(Guid) id!: Guid;
    @field(Guid) workspaceId!: Guid;
    @field(ExportedActiveBuffs) activeBuffs?: ExportedActiveBuffs;
    @field(ExportedPersonalWorldBuffs) personalWorldBuffs?: ExportedPersonalWorldBuffs;
}

interface Parameters { workspaceId: Guid; characterId: Guid }

export class PreparationForCharacter extends QueryFor<CharacterPreparation, Parameters> {
    static readonly sliceLocation = new SliceLocation('Characters', 'Preparation');
    static readonly part = new PartIdentity('ForeverAtlas.Characters.Preparation.CharacterPreparation', 'Characters', 'Preparation');
    readonly route = '/api/characters/preparation/preparation-for-character';
    readonly queryName = 'ForeverAtlas.Characters.Preparation.CharacterPreparation.PreparationForCharacter';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue = {} as CharacterPreparation;
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false), new ParameterDescriptor('characterId', Guid, false)];

    workspaceId!: Guid;
    characterId!: Guid;

    constructor() { super(CharacterPreparation, false); }
    get requiredRequestParameters(): string[] { return ['workspaceId', 'characterId']; }

    static use(args: Parameters) {
        return useQuery<CharacterPreparation, PreparationForCharacter, Parameters>(PreparationForCharacter, args);
    }
}
