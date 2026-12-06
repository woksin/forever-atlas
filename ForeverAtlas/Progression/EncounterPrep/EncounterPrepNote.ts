// Stand-in for the Arc-generated encounter prep note types until proxy generation is run.
import { field } from '@cratis/fundamentals';

export class EncounterPrepKey {
    @field(String) instance!: string;
    @field(String) boss!: string;
    @field(String) build!: string;
}

export class EncounterPrepNote {
    @field(EncounterPrepKey) key!: EncounterPrepKey;
    @field(String) text!: string;
}
