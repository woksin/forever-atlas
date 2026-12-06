// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies.
import { Command } from '@cratis/arc/commands';
import { useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';
import { PlannedTalent } from '../Plans/Plans';

export interface ISaveTalentBuild {
    buildId?: Guid;
    characterId?: Guid;
    newBuildName?: string;
    talents?: PlannedTalent[];
    workspaceId?: Guid;
}

export class SaveTalentBuild extends Command<ISaveTalentBuild> implements ISaveTalentBuild {
    static readonly sliceLocation = new ArcSliceLocation('Characters', 'Talents', 'SavingBuild');
    static readonly part = new PartIdentity('ForeverAtlas.Characters.Talents.SavingBuild.SaveTalentBuild', 'Characters', 'Talents', 'SavingBuild');
    readonly route = '/api/characters/talents/saving-build';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors = [
        new PropertyDescriptor('buildId', Guid, false),
        new PropertyDescriptor('characterId', Guid, false),
        new PropertyDescriptor('newBuildName', String, true),
        new PropertyDescriptor('talents', PlannedTalent, true),
        new PropertyDescriptor('workspaceId', Guid, false),
    ];

    constructor() { super(Object, false); }

    get requestParameters(): string[] { return []; }

    #buildId!: Guid;
    get buildId(): Guid { return this.#buildId; }
    set buildId(value: Guid) { this.#buildId = value; this.propertyChanged('buildId'); }
    #characterId!: Guid;
    get characterId(): Guid { return this.#characterId; }
    set characterId(value: Guid) { this.#characterId = value; this.propertyChanged('characterId'); }
    #newBuildName?: string;
    get newBuildName(): string | undefined { return this.#newBuildName; }
    set newBuildName(value: string | undefined) { this.#newBuildName = value; this.propertyChanged('newBuildName'); }
    #talents!: PlannedTalent[];
    get talents(): PlannedTalent[] { return this.#talents; }
    set talents(value: PlannedTalent[]) { this.#talents = value; this.propertyChanged('talents'); }
    #workspaceId!: Guid;
    get workspaceId(): Guid { return this.#workspaceId; }
    set workspaceId(value: Guid) { this.#workspaceId = value; this.propertyChanged('workspaceId'); }

    static use(initialValues?: ISaveTalentBuild) { return useCommand<SaveTalentBuild, ISaveTalentBuild>(SaveTalentBuild, initialValues); }
}
