// Types matching the API's JSON, so TypeScript checks how the data is used.

export type TicketStatus = 'open' | 'in_progress' | 'closed';
export type TicketPriority = 'low' | 'medium' | 'high';

export interface Ticket {
  id: number;
  title: string;
  description: string | null;
  status: TicketStatus;
  priority: TicketPriority;
  // ISO 8601 date and time text with a UTC offset, such as "2026-12-03T09:23:07.69+00:00".
  created_at: string;
  updated_at: string;
}

export interface PagedResponse<T> {
  items: T[];
  page: number;
  page_size: number;
  total_count: number;
  total_pages: number;
}

export interface TicketSummary {
  total: number;
  by_status: Record<TicketStatus, number>;
  by_priority: Record<TicketPriority, number>;
}

// The body sent to POST /api/tickets.
export interface NewTicket {
  title: string;
  description: string | null;
  priority: TicketPriority;
}

// The body sent to POST /api/auth/login and /api/auth/register.
export interface Credentials {
  email: string;
  password: string;
}

// The response to a successful login or registration.
export interface AuthResponse {
  access_token: string;
  // ISO 8601 date and time when the token stops working.
  expires_at: string;
  email: string;
}

// The standard error body the API returns for 400, 401, 404, 409 and 500 responses.
export interface ProblemDetails {
  title?: string;
  status?: number;
  detail?: string;
  errors?: Record<string, string[]>;
}

export const STATUSES: TicketStatus[] = ['open', 'in_progress', 'closed'];
export const PRIORITIES: TicketPriority[] = ['low', 'medium', 'high'];

export const STATUS_LABELS: Record<TicketStatus, string> = {
  open: 'Open',
  in_progress: 'In progress',
  closed: 'Closed',
};

export const PRIORITY_LABELS: Record<TicketPriority, string> = {
  low: 'Low',
  medium: 'Medium',
  high: 'High',
};
