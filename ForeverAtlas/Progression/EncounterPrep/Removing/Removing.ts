// Stand-in for the Arc-generated proxy for RemoveEncounterPrepNote.
import { Command } from '@cratis/arc/commands';
import { ClearCommandValues, SetCommandValues, useCommand } from '@cratis/arc.react/commands';
import { SliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';
import { EncounterPrepKey } from '../EncounterPrepNote';

export interface IRemoveEncounterPrepNote {
    workspaceId?: Guid;
    key?: EncounterPrepKey;
}

export class RemoveEncounterPrepNote extends Command<IRemoveEncounterPrepNote> implements IRemoveEncounterPrepNote {
    static readonly sliceLocation = new SliceLocation('Progression', 'EncounterPrep', 'Removing');
    static readonly part = new PartIdentity('ForeverAtlas.Progression.EncounterPrep.Removing.RemoveEncounterPrepNote', 'Progression', 'EncounterPrep', 'Removing');
    readonly route = '/api/progression/encounter-prep/removing';
    readonly treatWarningsAsErrors = false;
    readonly propertyDescriptors = [
        new PropertyDescriptor('workspaceId', Guid, false),
        new PropertyDescriptor('key', EncounterPrepKey, false),
    ];
    readonly requestParameters: string[] = [];
    #workspaceId?: Guid;
    #key?: EncounterPrepKey;

    constructor() { super(Object, false); }

    get workspaceId(): Guid | undefined { return this.#workspaceId; }
    set workspaceId(value: Guid | undefined) {
        this.#workspaceId = value;
        this.propertyChanged('workspaceId');
    }

    get key(): EncounterPrepKey | undefined { return this.#key; }
    set key(value: EncounterPrepKey | undefined) {
        this.#key = value;
        this.propertyChanged('key');
    }

    static use(initialValues?: IRemoveEncounterPrepNote): [RemoveEncounterPrepNote, SetCommandValues<IRemoveEncounterPrepNote>, ClearCommandValues] {
        return useCommand<RemoveEncounterPrepNote, IRemoveEncounterPrepNote>(RemoveEncounterPrepNote, initialValues);
    }
}
