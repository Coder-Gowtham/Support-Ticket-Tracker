import type { AuthResponse } from './types';

// sessionStorage keeps the login while this tab is open, including after a refresh,
// and forgets it when the tab is closed.
const STORAGE_KEY = 'ticket-tracker-session';

// Returns the saved login, or null if there isn't one or it has expired.
export function loadSession(): AuthResponse | null {
  const text = sessionStorage.getItem(STORAGE_KEY);
  if (!text) {
    return null;
  }
  try {
    const session = JSON.parse(text) as AuthResponse;
    if (new Date(session.expires_at) <= new Date()) {
      clearSession();
      return null;
    }
    return session;
  } catch {
    // The saved text isn't valid JSON, so throw it away.
    clearSession();
    return null;
  }
}

export function saveSession(session: AuthResponse) {
  sessionStorage.setItem(STORAGE_KEY, JSON.stringify(session));
}

export function clearSession() {
  sessionStorage.removeItem(STORAGE_KEY);
}
