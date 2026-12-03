import { clearSession, loadSession } from './auth';
import type {
  AuthResponse,
  Credentials,
  NewTicket,
  PagedResponse,
  ProblemDetails,
  Ticket,
  TicketStatus,
  TicketSummary,
} from './types';

// An error response from the API, with any field errors from a 400 response.
export class ApiError extends Error {
  readonly status: number;
  readonly fieldErrors: Record<string, string[]>;

  constructor(status: number, problem: ProblemDetails | null) {
    super(problem?.detail ?? problem?.title ?? fallbackMessage(status));
    this.status = status;
    this.fieldErrors = problem?.errors ?? {};
  }
}

// A message for error responses without a ProblemDetails body.
function fallbackMessage(status: number): string {
  // 502, 503 and 504 come from the proxy when the API isn't running or doesn't answer.
  if (status >= 502 && status <= 504) {
    return 'Could not reach the server. Check that the API is running.';
  }
  if (status >= 500) {
    return 'The server had a problem. Try again later.';
  }
  return `The request failed with status ${status}.`;
}

export function errorMessage(error: unknown): string {
  return error instanceof Error ? error.message : 'Something went wrong.';
}

// Called when the API rejects the saved token, for example because it has expired.
let unauthorizedHandler: (() => void) | null = null;

export function setUnauthorizedHandler(handler: (() => void) | null) {
  unauthorizedHandler = handler;
}

// Sends a request and returns the JSON response as type T, or throws an ApiError.
async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  // Send the login token, if there is one, as "Authorization: Bearer <token>".
  const token = loadSession()?.access_token;
  const headers: Record<string, string> = {};
  if (init.body) {
    headers['Content-Type'] = 'application/json';
  }
  if (token) {
    headers.Authorization = `Bearer ${token}`;
  }

  let response: Response;
  try {
    response = await fetch(path, { ...init, headers });
  } catch (error) {
    // A cancelled request is not an error to show, so pass it on unchanged.
    if (error instanceof DOMException && error.name === 'AbortError') {
      throw error;
    }
    throw new ApiError(0, { title: 'Could not reach the server. Check that the API is running.' });
  }

  if (!response.ok) {
    // 401 with a token means the token is no longer accepted, so log out.
    // 401 without one is a failed login, which the login form shows.
    if (response.status === 401 && token) {
      clearSession();
      unauthorizedHandler?.();
    }
    // Error bodies should be ProblemDetails JSON. If not, use a general message.
    const problem = (await response.json().catch(() => null)) as ProblemDetails | null;
    throw new ApiError(response.status, problem);
  }

  // 204 No Content has no body to read.
  if (response.status === 204) {
    return undefined as T;
  }

  return (await response.json()) as T;
}

export function login(credentials: Credentials) {
  return request<AuthResponse>('/api/auth/login', { method: 'POST', body: JSON.stringify(credentials) });
}

export function register(credentials: Credentials) {
  return request<AuthResponse>('/api/auth/register', { method: 'POST', body: JSON.stringify(credentials) });
}

export interface TicketQuery {
  status: TicketStatus | '';
  search: string;
  page: number;
  pageSize: number;
}

export function listTickets(query: TicketQuery, signal?: AbortSignal) {
  const params = new URLSearchParams({ page: String(query.page), page_size: String(query.pageSize) });
  if (query.status) {
    params.set('status', query.status);
  }
  if (query.search) {
    params.set('search', query.search);
  }
  return request<PagedResponse<Ticket>>(`/api/tickets?${params}`, { signal });
}

export function getSummary(signal?: AbortSignal) {
  return request<TicketSummary>('/api/tickets/summary', { signal });
}

export function createTicket(ticket: NewTicket) {
  return request<Ticket>('/api/tickets', { method: 'POST', body: JSON.stringify(ticket) });
}

export function updateTicketStatus(id: number, status: TicketStatus) {
  return request<Ticket>(`/api/tickets/${id}/status`, { method: 'PATCH', body: JSON.stringify({ status }) });
}

export function deleteTicket(id: number) {
  return request<void>(`/api/tickets/${id}`, { method: 'DELETE' });
}
