// Hand-written in generated Arc proxy style.
import { Command } from '@cratis/arc/commands';
import { ClearCommandValues, SetCommandValues, useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';

export interface IUndoChange {
    changeId?: number;
    streamId?: Guid;
    workspaceId?: Guid;
}

export class UndoChange extends Command<IUndoChange> implements IUndoChange {
    static readonly sliceLocation = new ArcSliceLocation('Workspaces', 'Changes', 'Undoing');
    static readonly part = new PartIdentity('ForeverAtlas.Workspaces.Changes.Undoing.UndoChange', 'Workspaces', 'Changes', 'Undoing');
    readonly route = '/api/workspaces/changes/undoing';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors: PropertyDescriptor[] = [
        new PropertyDescriptor('changeId', Number, false),
        new PropertyDescriptor('streamId', Guid, true),
        new PropertyDescriptor('workspaceId', Guid, false),
    ];
    get requestParameters(): string[] { return []; }
    #changeId?: number;
    #streamId?: Guid;
    #workspaceId?: Guid;

    constructor() { super(Object, false); }

    get changeId(): number | undefined { return this.#changeId; }
    set changeId(value: number | undefined) {
        this.#changeId = value;
        this.propertyChanged('changeId');
    }

    get streamId(): Guid | undefined { return this.#streamId; }
    set streamId(value: Guid | undefined) {
        this.#streamId = value;
        this.propertyChanged('streamId');
    }

    get workspaceId(): Guid | undefined { return this.#workspaceId; }
    set workspaceId(value: Guid | undefined) {
        this.#workspaceId = value;
        this.propertyChanged('workspaceId');
    }

    static use(initialValues?: IUndoChange): [UndoChange, SetCommandValues<IUndoChange>, ClearCommandValues] {
        return useCommand<UndoChange, IUndoChange>(UndoChange, initialValues);
    }
}
