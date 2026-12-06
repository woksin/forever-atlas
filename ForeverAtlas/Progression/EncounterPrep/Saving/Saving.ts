// Stand-in for the Arc-generated proxy for SaveEncounterPrepNote.
import { Command } from '@cratis/arc/commands';
import { ClearCommandValues, SetCommandValues, useCommand } from '@cratis/arc.react/commands';
import { SliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';
import { EncounterPrepNote } from '../EncounterPrepNote';

export interface ISaveEncounterPrepNote {
    workspaceId?: Guid;
    note?: EncounterPrepNote;
}

export class SaveEncounterPrepNote extends Command<ISaveEncounterPrepNote> implements ISaveEncounterPrepNote {
    static readonly sliceLocation = new SliceLocation('Progression', 'EncounterPrep', 'Saving');
    static readonly part = new PartIdentity('ForeverAtlas.Progression.EncounterPrep.Saving.SaveEncounterPrepNote', 'Progression', 'EncounterPrep', 'Saving');
    readonly route = '/api/progression/encounter-prep/saving';
    readonly treatWarningsAsErrors = false;
    readonly propertyDescriptors = [
        new PropertyDescriptor('workspaceId', Guid, false),
        new PropertyDescriptor('note', EncounterPrepNote, false),
    ];
    readonly requestParameters: string[] = [];
    #workspaceId?: Guid;
    #note?: EncounterPrepNote;

    constructor() { super(Object, false); }

    get workspaceId(): Guid | undefined { return this.#workspaceId; }
    set workspaceId(value: Guid | undefined) {
        this.#workspaceId = value;
        this.propertyChanged('workspaceId');
    }

    get note(): EncounterPrepNote | undefined { return this.#note; }
    set note(value: EncounterPrepNote | undefined) {
        this.#note = value;
        this.propertyChanged('note');
    }

    static use(initialValues?: ISaveEncounterPrepNote): [SaveEncounterPrepNote, SetCommandValues<ISaveEncounterPrepNote>, ClearCommandValues] {
        return useCommand<SaveEncounterPrepNote, ISaveEncounterPrepNote>(SaveEncounterPrepNote, initialValues);
    }
}
