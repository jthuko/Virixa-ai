import { Link } from "react-router-dom";
import { AppShell } from "../layout/app-shell";

export function BillingPage() {
  return (
    <AppShell title="Billing">
      <div className="grid gap-6 lg:grid-cols-[1.1fr_0.9fr]">
        <div className="rounded-[2rem] border border-slate-200 bg-white p-6 shadow-sm">
          <div className="mb-6">
            <p className="text-sm font-semibold uppercase tracking-[0.35em] text-sky-600">Current subscription</p>
            <h2 className="mt-2 text-2xl font-semibold text-slate-900">Growth Plan</h2>
          </div>
          <div className="grid gap-4 sm:grid-cols-3">
            <div className="rounded-2xl border border-slate-200 bg-slate-50 p-4">
              <p className="text-sm text-slate-500">Monthly Credits</p>
              <p className="mt-2 text-xl font-semibold text-slate-900">120</p>
            </div>
            <div className="rounded-2xl border border-slate-200 bg-slate-50 p-4">
              <p className="text-sm text-slate-500">Videos Used</p>
              <p className="mt-2 text-xl font-semibold text-slate-900">24</p>
            </div>
            <div className="rounded-2xl border border-slate-200 bg-slate-50 p-4">
              <p className="text-sm text-slate-500">Videos Remaining</p>
              <p className="mt-2 text-xl font-semibold text-slate-900">96</p>
            </div>
          </div>
        </div>

        <div className="space-y-4 rounded-[2rem] border border-slate-200 bg-white p-6 shadow-sm">
          <h2 className="text-xl font-semibold text-slate-900">Plan Actions</h2>
          <div className="flex flex-col gap-3">
            <button className="rounded-2xl border border-slate-200 px-4 py-3 text-sm font-medium text-slate-700 transition hover:border-sky-400 hover:text-sky-700">
              Upgrade Plan
            </button>
            <button className="rounded-2xl border border-slate-200 px-4 py-3 text-sm font-medium text-slate-700 transition hover:border-sky-400 hover:text-sky-700">
              Buy More Credits
            </button>
            <Link to="/dashboard" className="rounded-2xl bg-sky-600 px-4 py-3 text-center text-sm font-semibold text-white transition hover:bg-sky-700">
              Back to Dashboard
            </Link>
          </div>
        </div>
      </div>
    </AppShell>
  );
}
