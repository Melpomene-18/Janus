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

    if (isLoading) {
        return (
            <section className="max-w-xl mx-auto bg-white p-8 rounded-xl border border-stone-200 shadow-sm text-center">
                <p className="text-sm text-stone-500">Loading event details...</p>
            </section>
        );
    }

    if (error || !event) {
        return (
            <section className="max-w-xl mx-auto bg-white p-6 sm:p-8 rounded-xl border border-stone-200 shadow-sm">
                <div role="alert" className="p-4 text-sm text-red-700 text-center bg-red-100 border border-red-200 rounded-lg">
                    {error ?? "Event not found or something went wrong."}
                </div>
            </section>
        );
    }

    const formattedDate = new Date(event.startsAt).toLocaleString(undefined, {
        weekday: 'short',
        month: 'short',
        day: 'numeric',
        hour: 'numeric',
        minute: '2-digit',
    });

    const isFull = event.spotsLeft === 0;

    return (
        <section className="max-w-xl mx-auto bg-white p-6 sm:p-8 rounded-lg border border-stone-300 shadow-sm space-y-6">
            <div className="space-y-2">
                <span
                    className={`text-xs font-medium ${
                        isFull
                            ? 'text-stone-700'
                            : 'text-orange-800'
                    }`}
                >
                    {isFull ? 'Event Full - Waitlist Open' : `${event.spotsLeft} ${event.spotsLeft === 1 ? 'spot' : 'spots'} left`}
                </span>

                <h1 className="text-2xl font-bold text-stone-900">{event.title}</h1>

                {event.description && (
                    <p className="text-sm text-stone-600 whitespace-pre-line">
                        {event.description}
                    </p>
                )}
            </div>

            <div className="p-4 bg-stone-50 border border-stone-200 rounded-lg space-y-2.5 text-sm">
                <div className="flex items-start gap-2.5 text-stone-700">
                    <span className="font-medium text-stone-900 shrink-0">When:</span>
                    <span>{formattedDate}</span>
                </div>
                <div className="flex items-start gap-2.5 text-stone-700">
                    <span className="font-medium text-stone-900 shrink-0">Where:</span>
                    <span>{event.location}</span>
                </div>
            </div>

            {myRsvp === null ? (
                <form onSubmit={handleSubmit} className="space-y-5 pt-2 border-t border-stone-100">
                    <div className="space-y-1">
                        <h2 className="text-base font-semibold text-stone-900">
                            {isFull ? 'Join the Waitlist' : 'RSVP to this event'}
                        </h2>
                        {isFull && (
                            <p className="text-xs text-slate-600">
                                All spots are currently claimed. However, you may submit your details to join the waitlist.
                            </p>
                        )}
                    </div>

                    <div className="flex flex-col gap-1.5">
                        <label htmlFor="displayName" className="text-sm font-medium text-stone-700">
                            Display Name <span className="text-orange-600">*</span>
                        </label>
                        <input
                            required
                            type="text"
                            id="displayName"
                            name="displayName"
                            placeholder="Your name"
                            value={formData.displayName}
                            onChange={handleChange}
                            maxLength={100}
                            className="px-3 py-2 border border-stone-300 rounded-lg text-stone-900 placeholder:text-stone-400 focus:outline-none focus:ring-2 focus:ring-orange-500 focus:border-orange-500"
                        />
                    </div>

                    <div className="flex flex-col gap-1.5">
                        <label htmlFor="email" className="text-sm font-medium text-stone-700">
                            Email <span className="text-stone-400 font-normal">(optional)</span>
                        </label>
                        <input
                            type="email"
                            id="email"
                            name="email"
                            autoComplete="email"
                            placeholder="you@example.com"
                            value={formData.email ?? ''}
                            onChange={handleChange}
                            maxLength={254}
                            className="px-3 py-2 border border-stone-300 rounded-lg text-stone-900 placeholder:text-stone-400 focus:outline-none focus:ring-2 focus:ring-orange-500 focus:border-orange-500"
                        />
                    </div>

                    {submitError && (
                        <div role="alert" className="p-3 text-sm text-red-700 bg-red-50 border border-red-200 rounded-lg">
                            {submitError}
                        </div>
                    )}

                    <button
                        type="submit"
                        disabled={isSubmitting || formData.displayName.trim() === ''}
                        className={`w-full py-2.5 px-4 text-white font-medium rounded-lg disabled:opacity-50 disabled:cursor-not-allowed shadow-sm ${
                            isFull
                                ? 'bg-slate-900 hover:bg-slate-800'
                                : 'bg-orange-600 hover:bg-orange-700'
                        }`}
                    >
                        {isSubmitting
                            ? 'Submitting...'
                            : isFull
                            ? 'Join Waitlist'
                            : 'Submit RSVP'}
                    </button>
                </form>
                ) : (
                <div className="pt-2 border-t border-stone-100 space-y-4">
                    <div
                        className={`p-4 rounded-lg border flex items-center justify-between gap-4 ${
                            myRsvp.status === "Going"
                                ? 'bg-orange-100 border-orange-300 text-orange-950'
                                : 'bg-slate-900 border-slate-800 text-slate-100'
                        }`}
                    >
                        <div className="space-y-0.5">
                            <span className="block font-semibold text-sm">
                                {myRsvp.status === "Going"
                                    ? "You're going!"
                                    : "You're on the waitlist."}
                            </span>
                            <span
                                className={`block text-xs ${
                                    myRsvp.status === "Going"
                                        ? 'text-orange-800'
                                        : 'text-slate-300'
                                }`}
                            >
                                {myRsvp.status === "Going"
                                    ? "Your spot is reserved."
                                    : "We'll move you up if a spot opens."}
                            </span>
                        </div>

                        <button
                            type="button"
                            onClick={handleCancel}
                            disabled={isSubmitting}
                            className={`shrink-0 px-3 py-1.5 text-xs font-medium rounded-lg border disabled:opacity-50 ${
                                myRsvp.status === "Going"
                                    ? 'bg-white border-orange-200 text-stone-700 hover:bg-red-50 hover:text-red-700 hover:border-red-200'
                                    : 'bg-slate-800 border-slate-700 text-slate-200 hover:bg-red-950 hover:text-red-300 hover:border-red-800'
                            }`}
                        >
                            {isSubmitting ? 'Canceling...' : 'Cancel RSVP'}
                        </button>
                    </div>

                    {submitError && (
                        <div role="alert" className="p-3 text-sm text-red-700 text-center bg-red-100 border border-red-200 rounded-lg">
                            {submitError}
                        </div>
                    )}
                </div>
            )}
        </section>
    );
}