// Hand-written Arc proxy; replace on the next proxy generation.
import { Command } from '@cratis/arc/commands';
import { ClearCommandValues, SetCommandValues, useCommand } from '@cratis/arc.react/commands';
import { PartIdentity, PropertyDescriptor, SliceLocation } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';

export interface ISetRaidPrepManualItem {
    workspaceId?: Guid;
    assignmentId?: Guid;
    itemIndex?: number;
    isChecked?: boolean;
}

export class SetRaidPrepManualItem extends Command<ISetRaidPrepManualItem> implements ISetRaidPrepManualItem {
    static readonly sliceLocation = new SliceLocation('Progression', 'RaidPrep', 'Checking');
    static readonly part = new PartIdentity('ForeverAtlas.Progression.RaidPrep.Checking.SetRaidPrepManualItem', 'Progression', 'RaidPrep', 'Checking');
    readonly route = '/api/progression/raid-prep/checking';
    readonly treatWarningsAsErrors = false;
    readonly propertyDescriptors = [
        new PropertyDescriptor('workspaceId', Guid, false),
        new PropertyDescriptor('assignmentId', Guid, false),
        new PropertyDescriptor('itemIndex', Number, false),
        new PropertyDescriptor('isChecked', Boolean, false),
    ];
    readonly requestParameters: string[] = [];
    #workspaceId?: Guid;
    #assignmentId?: Guid;
    #itemIndex?: number;
    #isChecked?: boolean;

    constructor() {
        super(Object, false);
    }

    get workspaceId(): Guid | undefined { return this.#workspaceId; }
    set workspaceId(value: Guid | undefined) {
        this.#workspaceId = value;
        this.propertyChanged('workspaceId');
    }

    get assignmentId(): Guid | undefined { return this.#assignmentId; }
    set assignmentId(value: Guid | undefined) {
        this.#assignmentId = value;
        this.propertyChanged('assignmentId');
    }

    get itemIndex(): number | undefined { return this.#itemIndex; }
    set itemIndex(value: number | undefined) {
        this.#itemIndex = value;
        this.propertyChanged('itemIndex');
    }

    get isChecked(): boolean | undefined { return this.#isChecked; }
    set isChecked(value: boolean | undefined) {
        this.#isChecked = value;
        this.propertyChanged('isChecked');
    }

    static use(initialValues?: ISetRaidPrepManualItem): [SetRaidPrepManualItem, SetCommandValues<ISetRaidPrepManualItem>, ClearCommandValues] {
        return useCommand<SetRaidPrepManualItem, ISetRaidPrepManualItem>(SetRaidPrepManualItem, initialValues);
    }
}
