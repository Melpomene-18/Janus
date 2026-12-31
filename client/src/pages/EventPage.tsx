import { useParams } from "react-router";
import { useEffect, useCallback, useState, type SubmitEvent, type ChangeEvent } from "react";
import type { EventDetails, MyRsvp, RsvpRequest } from "../types";
import { apiFetch, getErrorMessage } from "../services/api";
import getSessionToken from "../helpers/sessionToken";

export default function EventPage() {
    const INITIAL_STATE: RsvpRequest = {
        displayName: '',
        email: ''
    };
    const { id } = useParams() as { id: string }; // Wasn't sure how to handle this elegantly, but it should always exist anyways via., the router.

    const [event, setEvent] = useState<EventDetails | null>(null);
    const [myRsvp, setMyRsvp] = useState<MyRsvp | null>(null);
    const [isLoading, setIsLoading] = useState<boolean>(true);
    const [error, setError] = useState<string | null>(null);

    const [formData, setFormData] = useState<RsvpRequest>(INITIAL_STATE);
    const [isSubmitting, setIsSubmitting] = useState<boolean>(false);
    const [submitError, setSubmitError] = useState<string | null>(null);

    // Shared between useEffect and the RSVP/cancel handlers, so we memoize `load`
    // to keep a stable reference and prevent useEffect from infinitely re-running.
    const load = useCallback(async () => {
        try {
            setError(null);

            // Both fetches are independent of each other, so we can save some time by
            // running them both concurrently.
            const [eventUsingId, myRsvps] = await Promise.all([
                apiFetch<EventDetails>(`/events/${id}`),
                apiFetch<MyRsvp[]>('/me/rsvps', { token: getSessionToken() }),
            ]);
            const foundRsvp = myRsvps.find((r) => r.event.id === id) ?? null;

            setEvent(eventUsingId);
            setMyRsvp(foundRsvp);
        } catch (err) {
            setError(getErrorMessage(err));
        } finally {
            setIsLoading(false);
        }
    }, [id]);

    useEffect(() => {
        load();
    }, [load]);

    const handleChange = (e: ChangeEvent<HTMLInputElement>) => {
        const { name, value } = e.target;
        setFormData((prev) => ({ ...prev, [name]: value }));
    }

    const handleSubmit = async (e: SubmitEvent<HTMLFormElement>) => {
        e.preventDefault();
        try {
            setSubmitError(null);
            setIsSubmitting(true);
            
            await apiFetch(`/events/${id}/rsvp`, {
                method: 'POST',
                token: getSessionToken(),
                body: JSON.stringify({
                    displayName: formData.displayName.trim(),
                    email: formData.email?.trim() || undefined,
                }),
            });

            setFormData(INITIAL_STATE);
            await load();
        } catch (err) {
            setSubmitError(getErrorMessage(err));
        } finally {
            setIsSubmitting(false);
        }
    }

    const handleCancel = async () => {
        try {
            setSubmitError(null);
            setIsSubmitting(true);

            await apiFetch(`/events/${id}/rsvp`, {
                method: 'DELETE',
                token: getSessionToken(),
            });

            await load();
        } catch (err) {
            setSubmitError(getErrorMessage(err));
        } finally {
            setIsSubmitting(false);
        }
    }

    if (isLoading) return <p>Loading...</p>;
    if (error || !event) return <p>{error ?? "Something went wrong."}</p>;

    return (
        <div className="p-8 max-w-xl mx-auto">
            <h1 className="text-2xl font-bold">{event.title}</h1>
            {event.description && <p>{event.description}</p>}
            <p>{event.location}</p>
            <p>{new Date(event.startsAt).toLocaleString()}</p>
            <p>Spots left: {event.spotsLeft}</p>

            {myRsvp === null ? (
                <form onSubmit={handleSubmit}>
                    {event.spotsLeft === 0 && (
                        <p>This event is full. Submitting will put you on the waitlist.</p>
                    )}

                    <label htmlFor="displayName">Display Name</label>
                    <input 
                        required
                        type="text"
                        id="displayName"
                        name="displayName"
                        value={formData.displayName}
                        onChange={handleChange}
                    />

                    <label htmlFor="email">Email (optional)</label>
                    <input
                        type="email"
                        id="email"
                        name="email"
                        autoComplete="email"
                        value={formData.email}
                        onChange={handleChange}
                    />

                    <button type="submit" disabled={isSubmitting}>
                        Submit RSVP
                    </button>
                    {submitError && <p>{submitError}</p>}
                </form>
            ) : (
                <div>
                    <p>
                        {myRsvp.status === "Going"
                            ? "You're going!"
                            : "You're on the waitlist."}
                    </p>

                    <button type="button" onClick={handleCancel} disabled={isSubmitting}>
                        Cancel RSVP
                    </button>

                    {submitError && <p>{submitError}</p>}
                </div>
            )}
        </div>
    );
}