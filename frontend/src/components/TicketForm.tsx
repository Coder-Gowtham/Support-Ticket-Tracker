import { useState, type FormEvent } from 'react';
import { ApiError, errorMessage } from '../api';
import { PRIORITIES, PRIORITY_LABELS, type NewTicket, type TicketPriority } from '../types';

const TITLE_MAX = 120;
const DESCRIPTION_MAX = 4000;

interface TicketFormProps {
  onCreate: (ticket: NewTicket) => Promise<void>;
}

interface FieldErrors {
  title?: string;
  description?: string;
}

// Checks the same rules as the API, so most mistakes are shown without a request.
function validate(title: string, description: string): FieldErrors {
  const errors: FieldErrors = {};
  if (!title) {
    errors.title = 'Title is required.';
  } else if (title.length > TITLE_MAX) {
    errors.title = `Title must be ${TITLE_MAX} characters or fewer.`;
  }
  if (description.length > DESCRIPTION_MAX) {
    errors.description = 'Description must be 4,000 characters or fewer.';
  }
  return errors;
}

export function TicketForm({ onCreate }: TicketFormProps) {
  const [title, setTitle] = useState('');
  const [description, setDescription] = useState('');
  const [priority, setPriority] = useState<TicketPriority>('medium');
  const [errors, setErrors] = useState<FieldErrors>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [created, setCreated] = useState(false);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    // Stop the browser reloading the page, which is what a form does by default.
    event.preventDefault();
    setCreated(false);
    setFormError(null);

    const trimmedTitle = title.trim();
    const trimmedDescription = description.trim();
    const found = validate(trimmedTitle, trimmedDescription);
    setErrors(found);
    if (found.title || found.description) {
      return;
    }

    setSaving(true);
    try {
      await onCreate({ title: trimmedTitle, description: trimmedDescription || null, priority });
      setTitle('');
      setDescription('');
      setPriority('medium');
      setCreated(true);
    } catch (error) {
      // Show the API's field errors next to the fields, and anything else above the button.
      const fieldErrors = error instanceof ApiError ? error.fieldErrors : {};
      const serverErrors: FieldErrors = {
        title: fieldErrors.title?.[0],
        description: fieldErrors.description?.[0],
      };
      setErrors(serverErrors);
      if (!serverErrors.title && !serverErrors.description) {
        setFormError(errorMessage(error));
      }
    } finally {
      setSaving(false);
    }
  }

  // noValidate turns off the browser's own pop-up messages, so ours are shown instead.
  return (
    <form className="ticket-form" onSubmit={handleSubmit} noValidate>
      <label htmlFor="title">Title</label>
      <input
        id="title"
        value={title}
        aria-invalid={errors.title ? true : undefined}
        aria-describedby="title-hint title-error"
        onChange={(event) => {
          setTitle(event.target.value);
          setErrors((current) => ({ ...current, title: undefined }));
        }}
      />
      <p id="title-hint" className="hint">
        {title.trim().length}/{TITLE_MAX} characters
      </p>
      {errors.title && (
        <p id="title-error" className="field-error">
          {errors.title}
        </p>
      )}

      <label htmlFor="description">Description (optional)</label>
      <textarea
        id="description"
        rows={4}
        value={description}
        aria-invalid={errors.description ? true : undefined}
        aria-describedby="description-error"
        onChange={(event) => {
          setDescription(event.target.value);
          setErrors((current) => ({ ...current, description: undefined }));
        }}
      />
      {errors.description && (
        <p id="description-error" className="field-error">
          {errors.description}
        </p>
      )}

      <label htmlFor="priority">Priority</label>
      <select
        id="priority"
        value={priority}
        onChange={(event) => setPriority(event.target.value as TicketPriority)}
      >
        {PRIORITIES.map((value) => (
          <option key={value} value={value}>
            {PRIORITY_LABELS[value]}
          </option>
        ))}
      </select>

      {formError && (
        <p className="message error" role="alert">
          {formError}
        </p>
      )}
      {created && (
        <p className="message success" role="status">
          Ticket created.
        </p>
      )}

      <button type="submit" disabled={saving}>
        {saving ? 'Creating…' : 'Create ticket'}
      </button>
    </form>
  );
}
