import { useEffect, useState } from 'react';
import { setUnauthorizedHandler } from './api';
import { clearSession, loadSession, saveSession } from './auth';
import { LoginForm } from './components/LoginForm';
import { TicketsPage } from './TicketsPage';
import type { AuthResponse } from './types';

// Shows the login screen, or the tickets once someone has logged in.
export default function App() {
  // The function form reads sessionStorage only once, on the first render.
  const [session, setSession] = useState<AuthResponse | null>(() => loadSession());
  const [notice, setNotice] = useState<string | null>(null);

  // If the API stops accepting the token, go back to the login screen with a message.
  useEffect(() => {
    setUnauthorizedHandler(() => {
      setSession(null);
      setNotice('Your session has expired. Log in again.');
    });
    return () => setUnauthorizedHandler(null);
  }, []);

  function handleLoggedIn(auth: AuthResponse) {
    saveSession(auth);
    setNotice(null);
    setSession(auth);
  }

  function handleLogout() {
    clearSession();
    setNotice(null);
    setSession(null);
  }

  return (
    <div className="app">
      <header className="app-header">
        <div className="header-inner">
          <h1>Support tickets</h1>
          {session && (
            <div className="account">
              <span>{session.email}</span>
              <button type="button" className="secondary" onClick={handleLogout}>
                Log out
              </button>
            </div>
          )}
        </div>
      </header>

      {session ? <TicketsPage /> : <LoginForm notice={notice} onLoggedIn={handleLoggedIn} />}
    </div>
  );
}
