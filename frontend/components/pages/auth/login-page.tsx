import { Link } from "react-router-dom";
import { PageShell } from "../../ui/page-shell";

export function LoginPage() {
  return (
    <PageShell>
      <div className="mx-auto flex min-h-screen max-w-5xl items-center justify-center px-6 py-16 lg:px-8">
        <div className="w-full max-w-xl rounded-[2rem] border border-slate-200 bg-white p-8 shadow-sm lg:p-10">
          <div className="mb-8 space-y-3">
            <p className="text-sm font-semibold uppercase tracking-[0.35em] text-sky-600">Welcome back</p>
            <h1 className="text-3xl font-semibold tracking-tight text-slate-950">Log in to your workspace</h1>
            <p className="text-lg leading-8 text-slate-600">Continue building and publishing your AI-powered video systems.</p>
          </div>

          <form className="space-y-4">
            <div>
              <label className="mb-2 block text-sm font-medium text-slate-700">Email</label>
              <input type="email" className="w-full rounded-2xl border border-slate-300 px-3 py-2.5 text-sm outline-none focus:border-sky-500" placeholder="you@company.com" />
            </div>
            <div>
              <label className="mb-2 block text-sm font-medium text-slate-700">Password</label>
              <input type="password" className="w-full rounded-2xl border border-slate-300 px-3 py-2.5 text-sm outline-none focus:border-sky-500" placeholder="••••••••" />
            </div>

            <div className="flex items-center justify-between text-sm">
              <button type="button" className="font-medium text-sky-700">Forgot Password</button>
              <Link to="/signup" className="font-medium text-sky-700">Create Account</Link>
            </div>

            <Link to="/dashboard" className="block w-full rounded-full bg-sky-600 px-4 py-3 text-center text-sm font-semibold text-white transition hover:bg-sky-700">
              Login
            </Link>
          </form>
        </div>
      </div>
    </PageShell>
  );
}
