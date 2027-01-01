import { getAdminToken, removeAdminToken, saveAdminToken } from "../helpers/adminToken";
import { useState, useEffect, useCallback } from 'react';
import { useParams, Link } from 'react-router';
import { ApiError, apiFetch, getErrorMessage } from "../services/api";
import type { ManageData } from "../types";

export default function ManageEventPage() {
    const { id } = useParams() as { id: string };

    const [error, setError] = useState<string | null>(null);
    const [actionError, setActionError] = useState<string | null>(null);
    const [isLoading, setIsLoading] = useState<boolean>(true);
    const [isCheckingIn, setIsCheckingIn] = useState<boolean>(false);
    const [data, setData] = useState<ManageData | null>(null);
    const [adminToken, setAdminToken] = useState<string | null>(null);

    const load = useCallback(async () => {
            if (!adminToken) return; // Will clean up later, optional doesn't equate to null, and null isn't undefined.
            setError(null);

            try {
                const result = await apiFetch<ManageData>(`/events/${id}/manage`, {
                    adminToken: adminToken,
                });
                setData(result);
            } catch (err) {
                setError(getErrorMessage(err));
                if (err instanceof ApiError && (err.status === 403 || err.status === 404)) {
                    removeAdminToken(id);
                    setAdminToken(null);
                }
            } finally {
                setIsLoading(false);
            }
    }, [id, adminToken]);

    const handleAction = async (rsvpId: string) => {
        if (!adminToken) return; // Will clean up later, optional doesn't equate to null, and null isn't undefined.

        setActionError(null);
        setIsCheckingIn(true);

        try {
            await apiFetch<null>(`/events/${id}/checkin/${rsvpId}`, {
                method: 'POST',
                adminToken: adminToken
            });
            await load();
        } catch (err) {
            setActionError(getErrorMessage(err));
            if (err instanceof ApiError && (err.status === 403 || err.status === 404)) {
                removeAdminToken(id);
                setAdminToken(null);
            }
        } finally {
            setIsCheckingIn(false);
        }
    }

    useEffect(() => {
        const run = () => {
            const admin = window.location.hash.slice(1);
            if (admin) {
                saveAdminToken(id, admin);
                history.replaceState(null, '', window.location.pathname);
            }
            const token = admin || getAdminToken(id);
            setAdminToken(token);

            if (!token) {
                setError("This page needs the admin link.");
                setIsLoading(false);
                return;
            }
        }

        run();
    }, [id]);

    useEffect(() => {
        if (adminToken) load();
    }, [adminToken, load]);
    
    if (isLoading) {
        return (
            <section className="max-w-xl mx-auto bg-white p-8 rounded-xl border border-stone-200 shadow-sm text-center">
                <p className="text-sm text-stone-500">Loading host dashboard...</p>
            </section>
        );
    }

    if (error || !data) {
        return (
            <section className="max-w-xl mx-auto bg-white p-6 sm:p-8 rounded-xl border border-stone-200 shadow-sm space-y-4">
                <div role="alert" className="p-4 text-sm text-red-700 text-center bg-red-100 border border-red-200 rounded-lg">
                    {error ?? "Unable to load event management."}
                </div>
                {id && (
                    <Link
                        to={`/e/${id}`}
                        className="inline-block text-sm font-medium text-orange-600 hover:text-orange-700"
                    >
                        Go to Public Event Page
                    </Link>
                )}
            </section>
        );
    }

    const goingCount = data.rsvps.filter((r) => r.status === "Going").length;
    const waitlistedCount = data.rsvps.filter((r) => r.status === "Waitlisted").length;
    const checkedInCount = data.rsvps.filter((r) => r.checkedInAt).length;

    const formattedDate = new Date(data.startsAt).toLocaleString(undefined, {
        weekday: 'short',
        month: 'short',
        day: 'numeric',
        hour: 'numeric',
        minute: '2-digit',
    });

    return (
        <section className="max-w-xl mx-auto space-y-6">
            <div className="bg-slate-900 text-slate-100 p-6 sm:p-7 rounded-lg border border-slate-800 shadow-sm space-y-4">
                <Link
                    to={`/e/${id}`}
                    className="text-xs font-medium text-slate-300 hover:text-orange-400"
                >
                    Public Page Link
                </Link>

                <div className="space-y-1">
                    <h1 className="text-2xl font-bold text-white">{data.title}</h1>
                    <p className="text-sm text-slate-300">
                        {formattedDate} - {data.location}
                    </p>
                </div>
            </div>

            <div className="grid grid-cols-3 gap-3">
                <div className="bg-white p-4 rounded-lg border border-stone-200 shadow-sm">
                    <span className="block text-xs font-medium text-stone-500">Going</span>
                    <span className="mt-1 block text-xl font-bold text-stone-900">
                        {goingCount}
                        <span className="text-sm font-normal text-stone-400"> / {data.capacity}</span>
                    </span>
                </div>

                <div className="bg-white p-4 rounded-lg border border-stone-200 shadow-sm">
                    <span className="block text-xs font-medium text-stone-500">Checked In</span>
                    <span className="mt-1 block text-xl font-bold text-orange-600">
                        {checkedInCount}
                        <span className="text-sm font-normal text-stone-400"> / {goingCount}</span>
                    </span>
                </div>

                <div className="bg-white p-4 rounded-lg border border-stone-200 shadow-sm">
                    <span className="block text-xs font-medium text-stone-500">Waitlisted</span>
                    <span className="mt-1 block text-xl font-bold text-slate-700">
                        {waitlistedCount}
                    </span>
                </div>
            </div>

            <div className="bg-white rounded-lg border border-stone-200 shadow-sm overflow-hidden">
                <div className="px-6 py-4 border-b border-stone-100 flex items-center justify-between">
                    <h2 className="text-base font-semibold text-stone-900">
                        Attendees ({data.rsvps.length})
                    </h2>
                </div>

                {actionError && (
                    <div role="alert" className="mx-6 mt-4 p-3 text-sm text-red-700 text-center bg-red-100 border border-red-200 rounded-lg">
                        {actionError}
                    </div>
                )}

                {data.rsvps.length === 0 ? (
                    <div className="p-8 text-center">
                        <p className="text-sm text-stone-500">No one has RSVPed yet.</p>
                    </div>
                ) : (
                    <ul className="divide-y divide-stone-100">
                        {data.rsvps.map((r) => {
                            const isGoing = r.status === "Going";
                            const checkedInTime = r.checkedInAt
                                ? new Date(r.checkedInAt).toLocaleTimeString([], {
                                    hour: 'numeric',
                                    minute: '2-digit',
                                })
                                : null;

                            return (
                                <li
                                    key={r.id}
                                    className="px-6 py-4 flex items-center justify-between gap-4 hover:bg-stone-50"
                                >
                                    <div className="min-w-0 space-y-0.5">
                                        <div className="flex items-center gap-2">
                                            <span className="font-medium text-sm text-stone-900 truncate">
                                                {r.displayName}
                                            </span>
                                            {!isGoing && (
                                                <span className="shrink-0 px-2 py-0.5 text-[11px] font-medium bg-slate-100 text-slate-700 rounded-full">
                                                    Waitlisted
                                                </span>
                                            )}
                                        </div>
                                        {r.email && (
                                            <span className="block text-xs text-stone-500 truncate">
                                                {r.email}
                                            </span>
                                        )}
                                    </div>

                                    <div className="shrink-0">
                                        {checkedInTime ? (
                                            <span className="inline-flex items-center px-2.5 py-1 text-xs font-medium bg-emerald-50 text-emerald-700 border border-emerald-200 rounded-lg">
                                                Checked in &bull; {checkedInTime}
                                            </span>
                                        ) : isGoing ? (
                                            <button
                                                type="button"
                                                onClick={() => handleAction(r.id)}
                                                disabled={isCheckingIn || !adminToken}
                                                className="px-4 py-2 text-xs font-medium text-white bg-orange-600 hover:bg-orange-700 shadow-sm rounded-sm disabled:opacity-50 disabled:cursor-not-allowed"
                                            >
                                                Check In
                                            </button>
                                        ) : null}
                                    </div>
                                </li>
                            );
                        })}
                    </ul>
                )}
            </div>
        </section>
    );
}