import { useState, type FormEvent } from "react";
import { Link, useNavigate } from "react-router-dom";
import { authRequest, changeSession } from "../../../lib/auth";
import { PageShell } from "../../ui/page-shell";

export function AccessPage({ mode }: { mode: "login" | "signup" }) {
  const [showPassword, setShowPassword] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const navigate = useNavigate();
  const login = mode === "login";

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const fields = new FormData(event.currentTarget);
    setBusy(true);
    setError("");
    try {
      const response = await changeSession(login ? "login" : "register", {
        email: String(fields.get("email")),
        password: String(fields.get("password")),
      });
      if (login && response.status === 409 && (await authRequest("me")).ok) {
        navigate("/dashboard", { replace: true });
      } else if (response.ok) {
        navigate(login ? "/dashboard" : "/login", { replace: true });
      } else if (login && response.status === 401) {
        setError("Check your email and password. If you tried several times, wait 15 minutes before trying again.");
      } else if (response.status === 429) {
        setError("Too many attempts. Wait a minute and try again.");
      } else if (!login && response.status === 400) {
        const data = await response.json();
        setError(Array.isArray(data.errors) ? data.errors.join(" ") : "Check your email and password.");
      } else {
        setError(login ? "Sign-in failed. Check your details or try again later." : "Registration could not be completed.");
      }
    } catch {
      setError("Account service is unavailable. Try again later.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <PageShell>
      <main className="mx-auto max-w-xl px-6 py-16">
        <Link to="/" className="text-sm font-semibold text-sky-700 hover:underline">Back to Virixa AI</Link>
        <section className="mt-6 rounded-3xl border border-slate-200 bg-white p-8 shadow-sm">
          <h1 className="text-3xl font-semibold tracking-tight">{login ? "Sign in" : "Create an account"}</h1>
          <form onSubmit={submit} className="mt-6 space-y-4">
            <label className="block text-sm font-medium">Email
              <input name="email" type="email" autoComplete="username" required maxLength={256}
                className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2" />
            </label>
            <div>
              <label htmlFor="account-password" className="block text-sm font-medium">Password</label>
              <div className="relative mt-1">
                <input id="account-password" name="password" type={showPassword ? "text" : "password"}
                  autoComplete={login ? "current-password" : "new-password"}
                  required minLength={login ? undefined : 12} maxLength={128}
                  className="w-full rounded-lg border border-slate-300 py-2 pl-3 pr-20" />
                <button type="button" onClick={() => setShowPassword(visible => !visible)}
                  aria-controls="account-password" aria-label={showPassword ? "Hide password" : "Show password"}
                  className="absolute inset-y-0 right-0 px-3 text-sm font-semibold text-sky-700 hover:underline">
                  {showPassword ? "Hide" : "Show"}
                </button>
              </div>
            </div>
            {error && <p role="alert" className="text-sm text-red-700">{error}</p>}
            <button type="submit" disabled={busy} className="rounded-full bg-sky-700 px-5 py-3 font-semibold text-white disabled:opacity-60">
              {busy ? "Please wait…" : login ? "Sign in" : "Create account"}
            </button>
          </form>
          <Link to={login ? "/signup" : "/login"} className="mt-5 inline-block text-sm font-semibold text-sky-700 hover:underline">
            {login ? "Create an account" : "Already have an account? Sign in"}
          </Link>
        </section>
      </main>
    </PageShell>
  );
}
