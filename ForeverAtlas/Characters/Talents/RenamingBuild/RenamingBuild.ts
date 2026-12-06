// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies.
import { Command } from '@cratis/arc/commands';
import { useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';

export interface IRenameTalentBuild {
    buildId?: Guid;
    characterId?: Guid;
    name?: string;
    workspaceId?: Guid;
}

export class RenameTalentBuild extends Command<IRenameTalentBuild> implements IRenameTalentBuild {
    static readonly sliceLocation = new ArcSliceLocation('Characters', 'Talents', 'RenamingBuild');
    static readonly part = new PartIdentity('ForeverAtlas.Characters.Talents.RenamingBuild.RenameTalentBuild', 'Characters', 'Talents', 'RenamingBuild');
    readonly route = '/api/characters/talents/renaming-build';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors = [
        new PropertyDescriptor('buildId', Guid, false),
        new PropertyDescriptor('characterId', Guid, false),
        new PropertyDescriptor('name', String, false),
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
    #name!: string;
    get name(): string { return this.#name; }
    set name(value: string) { this.#name = value; this.propertyChanged('name'); }
    #workspaceId!: Guid;
    get workspaceId(): Guid { return this.#workspaceId; }
    set workspaceId(value: Guid) { this.#workspaceId = value; this.propertyChanged('workspaceId'); }

    static use(initialValues?: IRenameTalentBuild) { return useCommand<RenameTalentBuild, IRenameTalentBuild>(RenameTalentBuild, initialValues); }
}
