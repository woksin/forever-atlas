// Stand-in for the Arc-generated proxy for EncounterPrepNoteRow.EncounterPrepInWorkspace.
import { ObservableQueryFor } from '@cratis/arc/queries';
import { ObservableQueryWhen, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import { EncounterPrepNote } from '../EncounterPrepNote';

export class EncounterPrepNoteRow {
    @field(String) id!: string;
    @field(Guid) workspaceId!: Guid;
    @field(EncounterPrepNote) note!: EncounterPrepNote;
}

interface EncounterPrepInWorkspaceParameters { workspaceId: Guid }

export class EncounterPrepInWorkspace extends ObservableQueryFor<EncounterPrepNoteRow[], EncounterPrepInWorkspaceParameters> {
    static readonly sliceLocation = new SliceLocation('Progression', 'EncounterPrep', 'Listing');
    static readonly part = new PartIdentity('ForeverAtlas.Progression.EncounterPrep.Listing.EncounterPrepNoteRow', 'Progression', 'EncounterPrep', 'Listing');
    readonly route = '/api/progression/encounter-prep/listing/encounter-prep-in-workspace';
    readonly queryName = 'ForeverAtlas.Progression.EncounterPrep.Listing.EncounterPrepNoteRow.EncounterPrepInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: EncounterPrepNoteRow[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false)];
    workspaceId!: Guid;

    constructor() { super(EncounterPrepNoteRow, true); }

    get requiredRequestParameters(): string[] { return ['workspaceId']; }

    static use(args?: EncounterPrepInWorkspaceParameters) {
        return useObservableQuery<EncounterPrepNoteRow[], EncounterPrepInWorkspace, EncounterPrepInWorkspaceParameters>(EncounterPrepInWorkspace, args);
    }

    static when(condition: boolean): ObservableQueryWhen<EncounterPrepInWorkspace, EncounterPrepNoteRow[], EncounterPrepInWorkspaceParameters> {
        return new ObservableQueryWhen<EncounterPrepInWorkspace, EncounterPrepNoteRow[], EncounterPrepInWorkspaceParameters>(EncounterPrepInWorkspace, condition);
    }
}
