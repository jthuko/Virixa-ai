import { Link } from "react-router-dom";
import { PageShell } from "../ui/page-shell";
import { StatCard } from "../ui/stat-card";

const metrics = [
  ["Active workflows", "3"], ["Workflow executions this month", "148"],
  ["Successful executions", "142"], ["Failed executions", "6"],
  ["Pending approvals", "4"], ["AI credits remaining", "74"], ["Connected integrations", "2"],
];

const executions = [
  { id: "demo-104", status: "Succeeded", trigger: "Website lead form", started: "14:02:01 UTC", completed: "14:02:03 UTC", steps: "Validate and deduplicate → qualify → assign", rule: "Known business domain and requested service", ai: "No", approval: "Not required", usage: "1 execution, 0 AI credits", error: "None" },
  { id: "demo-103", status: "Awaiting approval", trigger: "Webhook submission", started: "13:51:12 UTC", completed: "In progress", steps: "Validate → qualify → classify intent → request approval", rule: "High-value routing threshold", ai: "Yes, intent classification", approval: "Pending team review", usage: "1 execution, 1 AI credit", error: "None" },
  { id: "demo-102", status: "Failed", trigger: "Manual lead entry", started: "13:34:42 UTC", completed: "13:34:47 UTC", steps: "Validate → qualify → assign", rule: "Service region and routing group", ai: "No", approval: "Not required", usage: "1 execution, 0 AI credits", error: "The destination did not accept the assignment." },
];

export function DashboardPreviewPage() {
  return (
    <PageShell>
      <main className="mx-auto max-w-7xl px-6 py-10 lg:px-8">
        <Link to="/" className="text-sm font-semibold text-sky-700 hover:underline">Back to Virixa AI</Link>
        <header className="mt-6 rounded-3xl bg-slate-950 p-7 text-white sm:p-10">
          <p className="text-sm font-semibold text-sky-300">Demonstration data</p>
          <h1 className="mt-2 text-4xl font-semibold tracking-tight">Dashboard preview</h1>
          <p className="mt-3 max-w-xl text-slate-300">Explore sample workflow metrics and open an execution to see its rules, approvals, and usage.</p>
        </header>
        <div className="my-8 grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          {metrics.map(([label, value]) => <StatCard key={label} label={label} value={value} />)}
        </div>
        <section aria-labelledby="executions-title">
          <h2 id="executions-title" className="mb-4 text-2xl font-semibold">Sample executions</h2>
          <div className="space-y-3">
            {executions.map((execution) => (
              <details key={execution.id} className="rounded-2xl border border-slate-200 bg-white p-5">
                <summary className="cursor-pointer font-semibold">
                  <span className="ml-2">LeadOps qualification</span>
                  <span className="ml-3 text-sm font-medium text-sky-700">{execution.status}</span>
                </summary>
                <dl className="mt-4 grid gap-4 border-t border-slate-100 pt-4 sm:grid-cols-2 lg:grid-cols-3">
                  {[
                    ["Execution", execution.id], ["Trigger", execution.trigger], ["Status", execution.status],
                    ["Started", execution.started], ["Completed", execution.completed], ["Steps", execution.steps],
                    ["Rules evaluated", execution.rule], ["AI used", execution.ai], ["Approval", execution.approval],
                    ["Usage consumed", execution.usage], ["Error details", execution.error],
                  ].map(([label, value]) => (
                    <div key={label}>
                      <dt className="text-sm font-semibold text-slate-600">{label}</dt>
                      <dd className="mt-1 text-sm text-slate-950">{value}</dd>
                    </div>
                  ))}
                </dl>
              </details>
            ))}
          </div>
        </section>
      </main>
    </PageShell>
  );
}
