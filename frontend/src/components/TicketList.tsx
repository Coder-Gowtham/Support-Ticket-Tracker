import { useState } from 'react';
import { errorMessage } from '../api';
import { PRIORITY_LABELS, STATUSES, STATUS_LABELS, type PagedResponse, type Ticket, type TicketStatus } from '../types';

interface TicketListProps {
  data: PagedResponse<Ticket> | null;
  loading: boolean;
  error: string | null;
  onRetry: () => void;
  onPageChange: (page: number) => void;
  onChangeStatus: (id: number, status: TicketStatus) => Promise<void>;
  onDelete: (ticket: Ticket) => Promise<void>;
}

export function TicketList({ data, loading, error, onRetry, onPageChange, onChangeStatus, onDelete }: TicketListProps) {
  if (error) {
    return (
      <div className="message error" role="alert">
        <p>Couldn't load tickets. {error}</p>
        <button type="button" onClick={onRetry}>
          Try again
        </button>
      </div>
    );
  }

  // First load: nothing to show yet.
  if (!data) {
    return (
      <p className="message" role="status">
        Loading tickets…
      </p>
    );
  }

  if (data.items.length === 0) {
    return (
      <p className="message" role="status">
        {loading ? 'Loading tickets…' : 'No tickets match these filters.'}
      </p>
    );
  }

  // While new results load, keep showing the old ones, faded, so the page doesn't jump.
  return (
    <div aria-busy={loading}>
      <ul className={loading ? 'ticket-list loading' : 'ticket-list'}>
        {data.items.map((ticket) => (
          <TicketItem key={ticket.id} ticket={ticket} onChangeStatus={onChangeStatus} onDelete={onDelete} />
        ))}
      </ul>
      <nav className="pagination" aria-label="Pages">
        <button type="button" disabled={loading || data.page <= 1} onClick={() => onPageChange(data.page - 1)}>
          Previous
        </button>
        <span>
          Page {data.page} of {data.total_pages} ({data.total_count} {data.total_count === 1 ? 'ticket' : 'tickets'})
        </span>
        <button
          type="button"
          disabled={loading || data.page >= data.total_pages}
          onClick={() => onPageChange(data.page + 1)}
        >
          Next
        </button>
      </nav>
    </div>
  );
}

interface TicketItemProps {
  ticket: Ticket;
  onChangeStatus: (id: number, status: TicketStatus) => Promise<void>;
  onDelete: (ticket: Ticket) => Promise<void>;
}

function TicketItem({ ticket, onChangeStatus, onDelete }: TicketItemProps) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Runs a change for this ticket, disabling its controls and showing any error beside it.
  async function run(action: () => Promise<void>) {
    setBusy(true);
    setError(null);
    try {
      await action();
    } catch (actionError) {
      setError(errorMessage(actionError));
    } finally {
      setBusy(false);
    }
  }

  function handleDelete() {
    if (window.confirm(`Delete "${ticket.title}"? This can't be undone.`)) {
      void run(() => onDelete(ticket));
    }
  }

  return (
    // The status-... class gives each box a light colour for its status (see styles.css).
    <li className={`ticket status-${ticket.status}`}>
      <div className="ticket-header">
        <h3>{ticket.title}</h3>
        <span className={`badge priority-${ticket.priority}`}>{PRIORITY_LABELS[ticket.priority]} priority</span>
      </div>
      {ticket.description && <p className="ticket-description">{ticket.description}</p>}
      <p className="ticket-meta">
        #{ticket.id} · Created {formatDate(ticket.created_at)}
        {ticket.updated_at !== ticket.created_at && ` · Updated ${formatDate(ticket.updated_at)}`}
      </p>
      <div className="ticket-actions">
        <label>
          Status
          <select
            value={ticket.status}
            disabled={busy}
            aria-label={`Status of ${ticket.title}`}
            onChange={(event) => void run(() => onChangeStatus(ticket.id, event.target.value as TicketStatus))}
          >
            {STATUSES.map((value) => (
              <option key={value} value={value}>
                {STATUS_LABELS[value]}
              </option>
            ))}
          </select>
        </label>
        <button type="button" className="danger" disabled={busy} onClick={handleDelete}>
          Delete
        </button>
      </div>
      {error && (
        <p className="field-error" role="alert">
          {error}
        </p>
      )}
    </li>
  );
}

// Shows the time in the browser's own time zone and format.
function formatDate(value: string): string {
  return new Date(value).toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' });
}
