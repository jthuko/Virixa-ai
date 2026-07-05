import { Link } from "react-router-dom";
import { PageShell } from "../ui/page-shell";
import { StatCard } from "../ui/stat-card";

export function DashboardPreviewPage() {
  return (
    <PageShell>
      <div className="mx-auto flex max-w-7xl flex-col gap-8 px-6 py-8 lg:px-8">
        <div className="flex flex-col gap-4 rounded-[2rem] border border-slate-200 bg-white p-8 shadow-sm sm:flex-row sm:items-end sm:justify-between">
          <div>
            <p className="text-sm font-semibold uppercase tracking-[0.35em] text-sky-600">Dashboard Preview</p>
            <h1 className="mt-2 text-3xl font-semibold tracking-tight text-slate-950">A polished overview of the Virixa AI workspace</h1>
            <p className="mt-3 max-w-2xl text-lg leading-8 text-slate-600">
              This preview is read-only and intended for public visitors exploring the product experience.
            </p>
          </div>
          <Link to="/signup" className="inline-flex rounded-full bg-sky-600 px-5 py-3 text-sm font-semibold text-white transition hover:bg-sky-700">
            Choose Your Plan
          </Link>
        </div>

        <div className="grid gap-6 lg:grid-cols-4">
          <StatCard label="Videos Generated" value="184" accent="sky" />
          <StatCard label="Videos Remaining This Month" value="116" accent="violet" />
          <StatCard label="Connected Social Accounts" value="3" accent="sky" />
          <StatCard label="Subscription Plan" value="Growth" accent="violet" />
        </div>

        <div className="grid gap-6 lg:grid-cols-[1.2fr_0.8fr]">
          <div className="rounded-[2rem] border border-slate-200 bg-white p-6 shadow-sm">
            <h2 className="text-xl font-semibold text-slate-900">Recent Activity</h2>
            <p className="mt-1 text-sm text-slate-600">Sample activity from an automated content workflow.</p>
            <div className="mt-6 space-y-3">
              {[
                ["New video generated", "2 hours ago"],
                ["Scheduled post published", "Today"],
                ["Account connected", "Yesterday"],
              ].map(([item, time]) => (
                <div key={item} className="flex items-center justify-between rounded-2xl border border-slate-200 bg-slate-50 px-4 py-3">
                  <span className="text-sm font-medium text-slate-700">{item}</span>
                  <span className="text-sm text-slate-500">{time}</span>
                </div>
              ))}
            </div>
          </div>

          <div className="rounded-[2rem] border border-slate-200 bg-white p-6 shadow-sm">
            <h2 className="text-xl font-semibold text-slate-900">What this preview shows</h2>
            <ul className="mt-4 space-y-3 text-sm leading-7 text-slate-600">
              <li>• Public-facing product experience</li>
              <li>• Subscription-first workflow overview</li>
              <li>• Clean dashboard structure for future auth</li>
            </ul>
          </div>
        </div>
      </div>
    </PageShell>
  );
}
