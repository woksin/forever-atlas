// Hand-written in generated Arc proxy style.
import { Command } from '@cratis/arc/commands';
import { ClearCommandValues, SetCommandValues, useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';

export interface IUndoChanges {
    changeIds?: number[];
    streamIds?: Guid[];
    workspaceId?: Guid;
}

export class UndoChanges extends Command<IUndoChanges> implements IUndoChanges {
    static readonly sliceLocation = new ArcSliceLocation('Workspaces', 'Changes', 'UndoingGroup');
    static readonly part = new PartIdentity('ForeverAtlas.Workspaces.Changes.UndoingGroup.UndoChanges', 'Workspaces', 'Changes', 'UndoingGroup');
    readonly route = '/api/workspaces/changes/undoing-group';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors: PropertyDescriptor[] = [
        new PropertyDescriptor('changeIds', Array, false),
        new PropertyDescriptor('streamIds', Array, true),
        new PropertyDescriptor('workspaceId', Guid, false),
    ];
    get requestParameters(): string[] { return []; }
    #changeIds?: number[];
    #streamIds?: Guid[];
    #workspaceId?: Guid;

    constructor() { super(Object, false); }

    get changeIds(): number[] | undefined { return this.#changeIds; }
    set changeIds(value: number[] | undefined) {
        this.#changeIds = value;
        this.propertyChanged('changeIds');
    }

    get streamIds(): Guid[] | undefined { return this.#streamIds; }
    set streamIds(value: Guid[] | undefined) {
        this.#streamIds = value;
        this.propertyChanged('streamIds');
    }

    get workspaceId(): Guid | undefined { return this.#workspaceId; }
    set workspaceId(value: Guid | undefined) {
        this.#workspaceId = value;
        this.propertyChanged('workspaceId');
    }

    static use(initialValues?: IUndoChanges): [UndoChanges, SetCommandValues<IUndoChanges>, ClearCommandValues] {
        return useCommand<UndoChanges, IUndoChanges>(UndoChanges, initialValues);
    }
}
