import { useEffect, useState } from 'react';
import { createTicket, deleteTicket, errorMessage, getSummary, listTickets, updateTicketStatus } from './api';
import { SummaryPanel } from './components/SummaryPanel';
import { TicketForm } from './components/TicketForm';
import { TicketList } from './components/TicketList';
import {
  STATUSES,
  STATUS_LABELS,
  type NewTicket,
  type PagedResponse,
  type Ticket,
  type TicketStatus,
  type TicketSummary,
} from './types';

const PAGE_SIZE = 10;

export default function App() {
  // Filters. searchInput changes on every key press; search changes once typing pauses.
  const [status, setStatus] = useState<TicketStatus | ''>('');
  const [searchInput, setSearchInput] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  // Increasing this number makes the list and summary load again.
  const [refreshKey, setRefreshKey] = useState(0);

  const [tickets, setTickets] = useState<PagedResponse<Ticket> | null>(null);
  const [ticketsLoading, setTicketsLoading] = useState(true);
  const [ticketsError, setTicketsError] = useState<string | null>(null);

  const [summary, setSummary] = useState<TicketSummary | null>(null);
  const [summaryLoading, setSummaryLoading] = useState(true);
  const [summaryError, setSummaryError] = useState<string | null>(null);

  // Wait until typing pauses for 300 ms before searching, instead of sending a request per key.
  useEffect(() => {
    const timer = setTimeout(() => {
      const trimmed = searchInput.trim();
      if (trimmed !== search) {
        setSearch(trimmed);
        setPage(1);
      }
    }, 300);
    // If another key is pressed within 300 ms, cancel this timer and start a new one.
    return () => clearTimeout(timer);
  }, [searchInput, search]);

  // Load the list whenever a filter, the page or refreshKey changes.
  useEffect(() => {
    // Cancels this request if the filters change before it finishes, so old results can't replace newer ones.
    const controller = new AbortController();
    setTicketsLoading(true);
    setTicketsError(null);
    listTickets({ status, search, page, pageSize: PAGE_SIZE }, controller.signal)
      .then(setTickets)
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setTicketsError(errorMessage(error));
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setTicketsLoading(false);
        }
      });
    return () => controller.abort();
  }, [status, search, page, refreshKey]);

  // Load the summary at the start and after every change.
  useEffect(() => {
    const controller = new AbortController();
    setSummaryLoading(true);
    setSummaryError(null);
    getSummary(controller.signal)
      .then(setSummary)
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setSummaryError(errorMessage(error));
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setSummaryLoading(false);
        }
      });
    return () => controller.abort();
  }, [refreshKey]);

  function refresh() {
    setRefreshKey((key) => key + 1);
  }

  // Errors are not caught here: the form and list items show them next to what failed.
  async function handleCreate(ticket: NewTicket) {
    await createTicket(ticket);
    setPage(1);
    refresh();
  }

  async function handleChangeStatus(id: number, newStatus: TicketStatus) {
    await updateTicketStatus(id, newStatus);
    refresh();
  }

  async function handleDelete(ticket: Ticket) {
    await deleteTicket(ticket.id);
    // If that was the only ticket on this page, go back a page instead of showing an empty one.
    if (tickets && tickets.items.length === 1 && page > 1) {
      setPage(page - 1);
    }
    refresh();
  }

  return (
    <div className="app">
      <header className="app-header">
        <h1>Support tickets</h1>
      </header>

      <main className="layout">
        <section className="panel tickets-panel" aria-labelledby="tickets-heading">
          <h2 id="tickets-heading">Tickets</h2>
          <div className="filters">
            <label>
              Search titles
              <input
                type="search"
                value={searchInput}
                maxLength={120}
                placeholder="For example: printer"
                onChange={(event) => setSearchInput(event.target.value)}
              />
            </label>
            <label>
              Status
              <select
                value={status}
                onChange={(event) => {
                  setStatus(event.target.value as TicketStatus | '');
                  setPage(1);
                }}
              >
                <option value="">All statuses</option>
                {STATUSES.map((value) => (
                  <option key={value} value={value}>
                    {STATUS_LABELS[value]}
                  </option>
                ))}
              </select>
            </label>
          </div>
          <TicketList
            data={tickets}
            loading={ticketsLoading}
            error={ticketsError}
            onRetry={refresh}
            onPageChange={setPage}
            onChangeStatus={handleChangeStatus}
            onDelete={handleDelete}
          />
        </section>

        <aside className="sidebar">
          <section className="panel" aria-labelledby="new-ticket-heading">
            <h2 id="new-ticket-heading">New ticket</h2>
            <TicketForm onCreate={handleCreate} />
          </section>
          <SummaryPanel summary={summary} loading={summaryLoading} error={summaryError} onRetry={refresh} />
        </aside>
      </main>
    </div>
  );
}
