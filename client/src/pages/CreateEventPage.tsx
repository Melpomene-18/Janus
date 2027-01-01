import { useState, type ChangeEvent, type SubmitEvent } from 'react';
import type { CreateEventRequest, CreatedEvent } from '../types.ts';
import { apiFetch, getErrorMessage } from '../services/api';
import { saveAdminToken } from '../helpers/adminToken.ts';
import { Link } from 'react-router-dom';

export default function CreateEventPage() {
    const INITIAL_STATE: CreateEventRequest = {
        title: '',
        description: '',
        location: '',
        startsAt: '',
        capacity: 1,
    };
    const MAX_DESCRIPTION_LENGTH = 1000;

    const [formData, setFormData] = useState<CreateEventRequest>(INITIAL_STATE);
    const [created, setCreated] = useState<CreatedEvent | null>(null);
    const [error, setError] = useState<string | null>(null);
    const [isSubmitting, setIsSubmitting] = useState<boolean>(false);
    const [savedLocally, setSavedLocally] = useState<boolean | null>(null);
    const [copiedType, setCopiedType] = useState<string | null>(null);

    const handleChange = (e: ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) => {
        const { name, value, type } = e.target;

        // JavaScript treats number inputs strangely, translating them into strings of numbers.
        // Thus, we convert it to also comply with backend typing rules.
        setFormData((prev) => ({
            ...prev,
            [name]: type === 'number' ? Number(value) : value,
        }));
    };

    const handleSubmit = async (e: SubmitEvent<HTMLFormElement>) => {
        e.preventDefault();

        const payload: CreateEventRequest = {
            ...formData,
            description: formData.description?.trim() || undefined,
            startsAt: new Date(formData.startsAt).toISOString(),
        };

        try {
            setError(null);
            setIsSubmitting(true);

            const result = await apiFetch<CreatedEvent>("/events", {
                method: 'POST',
                body: JSON.stringify(payload)
            });

            // The backing logic in save admin token means that if the user doesn't enable cookies, it is impossible
            // to save the admin token, thus by setting a SavedLocally boolean, we can inform the user promptly.
            const saved = saveAdminToken(result.id, result.adminToken);
            setSavedLocally(saved);

            setCreated(result);
            setFormData(INITIAL_STATE);
        } catch (err) {
            setError(getErrorMessage(err));
        } finally {
            setIsSubmitting(false);
        }
    }

    const handleCopy = async (text: string, type: string) => {
        try {
            await navigator.clipboard.writeText(text);
            setCopiedType(type);
            setTimeout(() => setCopiedType(null), 2000);
        } catch (err) {
            console.error("Failed to copy link:", err);
        }
    }

    const isFormValid = 
        formData.title.trim() !== '' &&
        formData.location.trim() !== '' &&
        formData.startsAt !== '' &&
        formData.capacity > 0;

    if (created) {
        const publicUrl = `${window.location.origin}/e/${created.id}`;

        // Deliberately pass in the admin token as a url hash (#), so that it isn't sent to the server during HTTP requests.
        const privateUrl = `${window.location.origin}/e/${created.id}/manage#${created.adminToken}`;

        
        return (
            <section className="max-w-xl mx-auto bg-white p-6 sm:p-8 rounded-lg border border-stone-300 shadow-sm space-y-6">
                <div className="space-y-1">
                    <h1 className="text-2xl font-bold text-stone-900">Your RSVP links have been created</h1>
                    <p className="text-sm text-stone-600">
                        Share the public links with guests, and keep your private link safe.
                    </p>
                </div>

                <div className="space-y-2">
                    <label htmlFor="public-url" className="block text-sm font-medium text-stone-700">
                        Public Guest Link
                    </label>
                    <div className="flex items-center gap-2">
                        <input
                            id="public-url"
                            type="text"
                            readOnly
                            value={publicUrl}
                            className="w-full px-3 py-2 text-sm bg-stone-50 border border-stone-300 rounded-lg text-stone-700 select-all focus:outline-none focus:ring-2 focus:ring-orange-500"
                        />
                        <button
                            type="button"
                            onClick={() => handleCopy(publicUrl, "public")}
                            className="shrink-0 px-4 py-2 text-sm font-medium text-stone-700 bg-white border border-stone-300 rounded-lg hover:bg-stone-50"
                        >
                            {copiedType === "public" ? "Copied!" : "Copy"}
                        </button>
                    </div>
                </div>

                <div className="p-4 bg-slate-900 border border-slate-800 rounded-sm space-y-3 text-slate-100">
                    <div className="space-y-1">
                        <label htmlFor="private-url" className="block text-sm font-semibold text-white">
                            Private Admin Link
                        </label>
                        <p className="text-xs text-slate-300">
                            <strong className="text-orange-400">Note:</strong> You cannot recover a lost admin link. Store it securely.
                        </p>
                    </div>

                    <div className="flex items-center gap-2">
                        <input
                            id="private-url"
                            type="text"
                            readOnly
                            value={privateUrl}
                            className="w-full px-3 py-2 text-sm bg-slate-800 border border-slate-700 rounded-lg text-slate-100 select-all focus:outline-none focus:ring-2 focus:ring-orange-500"
                        />
                        <button
                            type="button"
                            onClick={() => handleCopy(privateUrl, "private")}
                            className="shrink-0 px-4 py-2 text-sm font-medium text-white bg-orange-600 hover:bg-orange-500 rounded-lg"
                        >
                            {copiedType === "private" ? "Copied!" : "Copy"}
                        </button>
                    </div>

                    {savedLocally === false && (
                        <p role="alert" className="text-xs font-medium text-red-400">
                            Your browser could not store the admin token automatically. Please copy and save this link somewhere safe.
                        </p>
                    )}
                </div>

                <div className="pt-4 border-t border-stone-100 flex justify-between items-center">
                    <Link
                        to={`/e/${created.id}`}
                        className="text-sm font-medium text-orange-600 hover:text-orange-700"
                    >
                        View Event Page
                    </Link>
                    <button
                        type="button"
                        onClick={() => setCreated(null)}
                        className="text-sm font-medium text-stone-600 hover:text-stone-900"
                    >
                        Create another event
                    </button>
                </div>
            </section>
        );
    }

    return (
        <section className="max-w-xl mx-auto bg-white p-6 sm:p-8 rounded-lg border border-stone-300 shadow-sm space-y-6">
            <div className="space-y-1">
                <h1 className="text-2xl font-bold text-stone-900">Create an Event</h1>
                <p className="text-sm text-stone-600">
                    Down below, fill out the form with valid details to generate a shareable RSVP.
                </p>
            </div>

            {error && (
                <div role="alert" className="p-3 text-sm text-red-700 text-center bg-red-100 border border-red-200 rounded-lg">
                    {error}
                </div>
            )}

            <form onSubmit={handleSubmit} className="space-y-5">
                <div className="flex flex-col gap-1.5">
                    <label htmlFor="title" className="text-sm font-medium text-stone-700">
                        Event Title <span className="text-orange-600">*</span>
                    </label>
                    <input
                        id="title"
                        name="title"
                        type="text"
                        placeholder="e.g., The end of the world, circa 2010"
                        value={formData.title}
                        onChange={handleChange}
                        required
                        maxLength={100}
                        className="px-3 py-2 border border-stone-300 rounded-lg text-stone-900 placeholder:text-stone-400 focus:outline-none focus:ring-2 focus:ring-orange-500 focus:border-orange-500"
                    />
                </div>

                <div className="flex flex-col gap-1.5">
                    <div className="flex justify-between items-baseline">
                        <label htmlFor="description" className="text-sm font-medium text-stone-700">
                            Description <span className="text-stone-400 font-normal">(optional)</span>
                        </label>
                        <span className="text-xs text-stone-400">
                            {formData.description?.length ?? 0} / {MAX_DESCRIPTION_LENGTH}
                        </span>
                    </div>
                    <textarea
                        id="description"
                        name="description"
                        rows={3}
                        maxLength={MAX_DESCRIPTION_LENGTH}
                        placeholder="Add parking info, dress code, what to bring, etc..."
                        value={formData.description ?? ''}
                        onChange={handleChange}
                        className="resize-none px-3 py-2 border border-stone-300 rounded-lg text-stone-900 placeholder:text-stone-400 focus:outline-none focus:ring-2 focus:ring-orange-500 focus:border-orange-500"
                    />
                </div>

                <div className="flex flex-col gap-1.5">
                    <label htmlFor="location" className="text-sm font-medium text-stone-700">
                        Location <span className="text-orange-600">*</span>
                    </label>
                    <input
                        id="location"
                        name="location"
                        type="text"
                        placeholder="123 ABC St or Virtual Link"
                        value={formData.location}
                        onChange={handleChange}
                        required
                        maxLength={100}
                        className="px-3 py-2 border border-stone-300 rounded-lg text-stone-900 placeholder:text-stone-400 focus:outline-none focus:ring-2 focus:ring-orange-500 focus:border-orange-500"
                    />
                </div>

                <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                    <div className="flex flex-col gap-1.5">
                        <label htmlFor="startsAt" className="text-sm font-medium text-stone-700">
                            Starts At <span className="text-orange-600">*</span>
                        </label>
                        <input
                            id="startsAt"
                            name="startsAt"
                            type="datetime-local"
                            value={formData.startsAt}
                            onChange={handleChange}
                            required
                            className="px-3 py-2 border border-stone-300 rounded-lg text-stone-900 focus:outline-none focus:ring-2 focus:ring-orange-500 focus:border-orange-500"
                        />
                    </div>

                    <div className="flex flex-col gap-1.5">
                        <label htmlFor="capacity" className="text-sm font-medium text-stone-700">
                            Capacity <span className="text-orange-600">*</span>
                        </label>
                        <input
                            id="capacity"
                            name="capacity"
                            type="number"
                            min={1}
                            max={500}
                            value={formData.capacity}
                            onChange={handleChange}
                            required
                            className="px-3 py-2 border border-stone-300 rounded-lg text-stone-900 focus:outline-none focus:ring-2 focus:ring-orange-500 focus:border-orange-500"
                        />
                    </div>
                </div>

                <button
                    type="submit"
                    disabled={!isFormValid || isSubmitting}
                    className="w-full py-2.5 px-4 bg-orange-600 text-white font-medium rounded-lg hover:bg-orange-700 disabled:opacity-50 disabled:cursor-not-allowed transition shadow-sm"
                >
                    {isSubmitting ? "Creating Event..." : "Create Event"}
                </button>
            </form>
        </section>
    );
}