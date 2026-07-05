import { Link, Navigate } from "react-router-dom";
import { AppShell } from "../layout/app-shell";
import { StatCard } from "../ui/stat-card";
import { getPlanLabel, getSelectedPlanKey, getStoredDevUser, isDevModeEnabled } from "../../lib/dev-auth";

export function DashboardPage() {
  const user = getStoredDevUser();
  const devModeEnabled = isDevModeEnabled();
  const selectedPlan = getSelectedPlanKey();

  if (!user && devModeEnabled) {
    return <Navigate to="/login" replace />;
  }

  return (
    <AppShell title="Dashboard">
      <div className="grid gap-6 lg:grid-cols-4">
        <StatCard label="Videos Generated" value="184" accent="sky" />
        <StatCard label="Videos Remaining This Month" value="116" accent="violet" />
        <StatCard label="Connected Social Accounts" value="3" accent="sky" />
        <StatCard label="Subscription Plan" value={getPlanLabel(selectedPlan)} accent="violet" />
      </div>

      <div className="grid gap-6 lg:grid-cols-[1.2fr_0.8fr]">
        <div className="rounded-[2rem] border border-slate-200 bg-white p-6 shadow-sm">
          <div className="mb-6 flex items-center justify-between">
            <div>
              <h2 className="text-xl font-semibold text-slate-900">Recent Activity</h2>
              <p className="mt-1 text-sm text-slate-600">Placeholder activity feed for upcoming automations.</p>
            </div>
          </div>
          <div className="space-y-3">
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

        <div className="space-y-4 rounded-[2rem] border border-slate-200 bg-white p-6 shadow-sm">
          <h2 className="text-xl font-semibold text-slate-900">Quick Actions</h2>
          <div className="flex flex-col gap-3">
            <Link to="/new-project" className="rounded-2xl border border-slate-200 px-4 py-3 text-sm font-medium text-slate-700 transition hover:border-sky-400 hover:text-sky-700">
              Create New Project
            </Link>
            <Link to="/settings" className="rounded-2xl border border-slate-200 px-4 py-3 text-sm font-medium text-slate-700 transition hover:border-sky-400 hover:text-sky-700">
              Connect Social Account
            </Link>
            <Link to="/billing" className="rounded-2xl border border-slate-200 px-4 py-3 text-sm font-medium text-slate-700 transition hover:border-sky-400 hover:text-sky-700">
              Upgrade Plan
            </Link>
          </div>
        </div>
      </div>
    </AppShell>
  );
}
