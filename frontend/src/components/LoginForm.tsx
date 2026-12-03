import { useState, type FormEvent } from 'react';
import { ApiError, errorMessage, login, register } from '../api';
import type { AuthResponse } from '../types';

type Mode = 'login' | 'register';

interface LoginFormProps {
  // A message to show above the form, such as "Your session has expired."
  notice: string | null;
  onLoggedIn: (auth: AuthResponse) => void;
}

interface FieldErrors {
  email?: string;
  password?: string;
}

// The same rules as the API. Registering also checks the password length.
function validate(mode: Mode, email: string, password: string): FieldErrors {
  const errors: FieldErrors = {};
  if (!email) {
    errors.email = 'Email is required.';
  } else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
    errors.email = 'Enter a valid email address.';
  }
  if (!password) {
    errors.password = 'Password is required.';
  } else if (mode === 'register' && (password.length < 8 || password.length > 100)) {
    errors.password = 'Password must be 8 to 100 characters.';
  }
  return errors;
}

// One form for both logging in and creating an account.
export function LoginForm({ notice, onLoggedIn }: LoginFormProps) {
  const [mode, setMode] = useState<Mode>('login');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [errors, setErrors] = useState<FieldErrors>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [sending, setSending] = useState(false);

  function switchMode() {
    setMode(mode === 'login' ? 'register' : 'login');
    setErrors({});
    setFormError(null);
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setFormError(null);

    const trimmedEmail = email.trim();
    const found = validate(mode, trimmedEmail, password);
    setErrors(found);
    if (found.email || found.password) {
      return;
    }

    setSending(true);
    try {
      const credentials = { email: trimmedEmail, password };
      const auth = mode === 'login' ? await login(credentials) : await register(credentials);
      // The form disappears after this, so there's nothing to reset.
      onLoggedIn(auth);
    } catch (error) {
      const fieldErrors = error instanceof ApiError ? error.fieldErrors : {};
      const serverErrors: FieldErrors = {
        email: fieldErrors.email?.[0],
        password: fieldErrors.password?.[0],
      };
      setErrors(serverErrors);
      if (!serverErrors.email && !serverErrors.password) {
        // For example "Email or password is incorrect." or "An account with this email already exists."
        setFormError(errorMessage(error));
      }
      setSending(false);
    }
  }

  const isLogin = mode === 'login';

  return (
    <main className="auth-layout">
      <section className="panel" aria-labelledby="auth-heading">
        <h2 id="auth-heading">{isLogin ? 'Log in' : 'Create an account'}</h2>

        {notice && (
          <p className="message" role="status">
            {notice}
          </p>
        )}

        <form className="ticket-form" onSubmit={handleSubmit} noValidate>
          <label htmlFor="email">Email</label>
          {/* autoComplete helps password managers fill in and save the details. */}
          <input
            id="email"
            type="email"
            autoComplete="username"
            value={email}
            aria-invalid={errors.email ? true : undefined}
            aria-describedby="email-error"
            onChange={(event) => {
              setEmail(event.target.value);
              setErrors((current) => ({ ...current, email: undefined }));
            }}
          />
          {errors.email && (
            <p id="email-error" className="field-error">
              {errors.email}
            </p>
          )}

          <label htmlFor="password">Password</label>
          <input
            id="password"
            type="password"
            autoComplete={isLogin ? 'current-password' : 'new-password'}
            value={password}
            aria-invalid={errors.password ? true : undefined}
            aria-describedby="password-hint password-error"
            onChange={(event) => {
              setPassword(event.target.value);
              setErrors((current) => ({ ...current, password: undefined }));
            }}
          />
          {!isLogin && (
            <p id="password-hint" className="hint">
              At least 8 characters.
            </p>
          )}
          {errors.password && (
            <p id="password-error" className="field-error">
              {errors.password}
            </p>
          )}

          {formError && (
            <p className="message error" role="alert">
              {formError}
            </p>
          )}

          <button type="submit" disabled={sending}>
            {sending ? 'Please wait…' : isLogin ? 'Log in' : 'Create account'}
          </button>
        </form>

        <p className="hint">
          {isLogin ? 'No account yet?' : 'Already have an account?'}{' '}
          <button type="button" className="link" onClick={switchMode}>
            {isLogin ? 'Create one' : 'Log in'}
          </button>
        </p>
      </section>
    </main>
  );
}
