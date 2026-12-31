import { useState, type ChangeEvent, type SubmitEvent } from 'react';
import type { CreateEventRequest, CreatedEvent } from '../types.ts';
import { apiFetch, getErrorMessage } from '../services/api';
import { saveAdminToken } from '../helpers/adminToken.ts';

export default function CreateEventPage() {
    const INITIAL_STATE: CreateEventRequest = {
        title: '',
        description: '',
        location: '',
        startsAt: '',
        capacity: 1,
    };

    const [formData, setFormData] = useState<CreateEventRequest>(INITIAL_STATE);
    const [created, setCreated] = useState<CreatedEvent | null>(null);
    const [error, setError] = useState<string | null>(null);
    const [isSubmitting, setIsSubmitting] = useState<boolean>(false);
    const [savedLocally, setSavedLocally] = useState<boolean | null>(null);
    const [copiedType, setCopiedType] = useState<string | null>(null);

    const handleChange = (e: ChangeEvent<HTMLInputElement>) => {
        const { name, value, type } = e.target;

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
        const privateUrl = `${window.location.origin}/e/${created.id}/manage#${created.adminToken}`;

        return (
            <div className="p-8 max-w-xl mx-auto">
                <p>
                    Public Link:{" "}
                    <a href={publicUrl}>
                        {publicUrl}
                    </a>
                </p>
                <button
                    type="button"
                    onClick={(() => handleCopy(publicUrl, "public"))}
                >
                    {copiedType === "public" ? "Copied!" : "Copy"}
                </button>

                <p>
                    Private Link:{" "}
                    <a href={privateUrl}>
                        {privateUrl}
                    </a>
                </p>
                <button
                    type="button"
                    onClick={() => handleCopy(privateUrl, "private")}
                >
                    {copiedType === "private" ? "Copied!" : "Copy"}
                </button>

                <p>If your admin link is lost, it cannot be recovered.</p>
                {savedLocally === false && <p>Your browser could not store the admin token. Please copy it down somewhere safe.</p>}

                <button type="button" onClick={() => setCreated(null)}>Create another event</button>
            </div>
        );
    }

    return (
        <div className="p-8 max-w-xl mx-auto">
            <h1 className="text-2xl font-bold">Create an RSVP Event</h1>
            
            <form onSubmit={handleSubmit}>
                <label htmlFor="title">Event Title</label>
                <input
                    id="title"
                    name="title"
                    type="text"
                    value={formData.title}
                    onChange={handleChange}
                    required
                />

                <label htmlFor="description">Description (optional)</label>
                <input
                    id="description"
                    name="description"
                    value={formData.description ?? ''}
                    onChange={handleChange}
                />

                <label htmlFor="location">Location</label>
                <input
                    id="location"
                    name="location"
                    type="text"
                    value={formData.location}
                    onChange={handleChange}
                    required
                />

                <label htmlFor="startsAt">Starts At</label>
                <input
                    id="startsAt"
                    name="startsAt"
                    type="datetime-local"
                    value={formData.startsAt}
                    onChange={handleChange}
                    required
                />

                <label htmlFor="capacity">Capacity</label>
                <input
                    id="capacity"
                    name="capacity"
                    type="number"
                    min={1}
                    max={500}
                    value={formData.capacity}
                    onChange={handleChange}
                    required
                />

                <button type="submit" disabled={!isFormValid || isSubmitting}>
                    Create Event
                </button>
            </form>
            <p>{error}</p>
        </div>
    );
}