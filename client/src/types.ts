export interface CreateEventRequest {
    title: string;
    description?: string;
    location: string;
    startsAt: string; // Maps to C# DateTime and DateTimeOffset.
    capacity: number;
}

export interface RsvpRequest {
    displayName: string;
    email?: string;
}

export interface CreatedEvent {
    id: string;
    adminToken: string;
}

export interface EventDetails {
    id: string;
    title: string;
    description?: string;
    location: string;
    startsAt: string;
    capacity: number;
    spotsLeft: number;
}

export type RsvpStatus = "Going" | "Waitlisted";

export interface MyRsvpEvent {
    id: string; // Guid.
    title: string;
    location: string;
    startsAt: string; // DateTimeOffset = ISO string.
}

export interface MyRsvp {
    status: RsvpStatus;
    event: MyRsvpEvent;
}

export interface ManageRsvp {
    id: string;
    displayName: string;
    email?: string;
    status: RsvpStatus;
    createdAt: string;
    checkedInAt?: string;
}

export interface ManageData {
    id: string;
    title: string;
    description?: string;
    location: string;
    capacity: number;
    startsAt: string;
    rsvps: ManageRsvp[];
}