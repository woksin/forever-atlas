import { field } from '@cratis/fundamentals';
import { SectionCompleteness } from '../../Accounts/Import/SectionCompleteness';

export class ActiveBuff {
    @field(Number) spellId!: number;
    @field(String) name!: string;
    @field(Number) remainingSeconds?: number;
}

export class ExportedActiveBuffs {
    @field(Number) version!: number;
    @field(Number) completeness!: SectionCompleteness;
    @field(Date) observedAt!: Date;
    @field(ActiveBuff, true) buffs!: ActiveBuff[];
}

export class WorldBuffGain {
    @field(String) id!: string;
    @field(Number) spellId!: number;
    @field(String) name!: string;
    @field(Date) at!: Date;
    @field(String) zone?: string;
}

export class ExportedPersonalWorldBuffs {
    @field(Number) version!: number;
    @field(Number) completeness!: SectionCompleteness;
    @field(Date) observedAt!: Date;
    @field(Boolean) supported!: boolean;
    @field(WorldBuffGain, true) rows!: WorldBuffGain[];
}
