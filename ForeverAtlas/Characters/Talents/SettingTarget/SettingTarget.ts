// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies.
import { Command } from '@cratis/arc/commands';
import { useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';

export interface ISetTalentBuildTarget {
    buildId?: Guid;
    characterId?: Guid;
    workspaceId?: Guid;
}

export class SetTalentBuildTarget extends Command<ISetTalentBuildTarget> implements ISetTalentBuildTarget {
    static readonly sliceLocation = new ArcSliceLocation('Characters', 'Talents', 'SettingTarget');
    static readonly part = new PartIdentity('ForeverAtlas.Characters.Talents.SettingTarget.SetTalentBuildTarget', 'Characters', 'Talents', 'SettingTarget');
    readonly route = '/api/characters/talents/setting-target';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors = [
        new PropertyDescriptor('buildId', Guid, true),
        new PropertyDescriptor('characterId', Guid, false),
        new PropertyDescriptor('workspaceId', Guid, false),
    ];

    constructor() { super(Object, false); }

    get requestParameters(): string[] { return []; }

    #buildId?: Guid;
    get buildId(): Guid | undefined { return this.#buildId; }
    set buildId(value: Guid | undefined) { this.#buildId = value; this.propertyChanged('buildId'); }
    #characterId!: Guid;
    get characterId(): Guid { return this.#characterId; }
    set characterId(value: Guid) { this.#characterId = value; this.propertyChanged('characterId'); }
    #workspaceId!: Guid;
    get workspaceId(): Guid { return this.#workspaceId; }
    set workspaceId(value: Guid) { this.#workspaceId = value; this.propertyChanged('workspaceId'); }

    static use(initialValues?: ISetTalentBuildTarget) { return useCommand<SetTalentBuildTarget, ISetTalentBuildTarget>(SetTalentBuildTarget, initialValues); }
}
