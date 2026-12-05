// Hand-written Cratis proxies for the demand evidence on GenericOpportunityPage.
import { field } from '@cratis/fundamentals';

export class AnnouncementAskMovement {
    @field(Date)
    startsAt!: Date;
    @field(Date)
    endsAt!: Date;
    @field(Number)
    beforeDays!: number;
    @field(Number)
    afterDays!: number;
    @field(Number)
    changePercent!: number;
    @field(String)
    basis!: string;
    @field(String)
    confidence!: string;
}

export class DemandWindow {
    @field(String)
    eventId!: string;
    @field(String)
    kind!: string;
    @field(String)
    label!: string;
    @field(String)
    basis!: string;
    @field(String)
    confidence!: string;
    @field(Date)
    eventAt!: Date;
    @field(Date)
    startsAt!: Date;
    @field(Date)
    endsAt!: Date;
    @field(Date)
    knownAt?: Date;
    @field(Date)
    publishedAt?: Date;
    @field(String)
    eventGameBuild?: string;
    @field(String)
    catalogSource?: string;
    @field(AnnouncementAskMovement)
    askMovement?: AnnouncementAskMovement;
}
