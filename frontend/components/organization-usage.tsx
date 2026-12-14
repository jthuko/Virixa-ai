import { useEffect, useState } from "react";
import { apiRequest } from "../lib/auth";

type Usage = {
  hasPaidEntitlement: boolean;
  isSimulation: boolean;
  periodEnd: string | null;
  periodStart: string | null;
  workflowAllowance: number;
  workflowsConsumed: number;
  workflowsReserved: number;
  aiCreditAllowance: number;
  aiCreditsAvailable: number;
};

export function OrganizationUsage({ id }: { id: string }) {
  const [usage, setUsage] = useState<Usage | null>(null);
  const [error, setError] = useState(false);

  useEffect(() => {
    const abort = new AbortController();
    void apiRequest(`/api/organizations/${id}/usage`, { signal: abort.signal })
      .then(async response => {
        if (!response.ok) throw new Error();
        const result: Usage = await response.json();
        if (!abort.signal.aborted) setUsage(result);
      })
      .catch(() => {
        if (!abort.signal.aborted) setError(true);
      });
    return () => abort.abort();
  }, [id]);

  if (error) return <p role="alert">Usage could not be loaded.</p>;
  if (!usage) return <p role="status">Loading usage…</p>;
  if (!usage.hasPaidEntitlement) return <p>An active paid subscription is required to run workflows.</p>;

  const remaining = Math.max(0, usage.workflowAllowance - usage.workflowsConsumed - usage.workflowsReserved);
  return (
    <dl className="grid gap-4 rounded-xl border border-slate-200 bg-white p-5 sm:grid-cols-2">
      <div><dt className="text-sm font-medium">Subscription status</dt><dd>Active</dd></div>
      <div><dt className="text-sm font-medium">Workflow executions remaining</dt><dd>{remaining.toLocaleString()}</dd></div>
      {remaining <= usage.workflowAllowance * 0.1 && <div className="bg-amber-50 p-3 text-amber-950 sm:col-span-2" role="status">
        <dt className="font-medium">Low workflow allowance</dt><dd>{remaining === 0 ? "All available execution units have been used or reserved." : "Less than or equal to ten percent of the workflow allowance remains."}</dd>
      </div>}
      {usage.isSimulation && <div className="sm:col-span-2">
        <dt className="text-sm font-medium">Development entitlement</dt>
        <dd>Workflow allowances and AI credits are simulated.</dd>
      </div>}
      <div>
        <dt className="text-sm font-medium">Workflow executions used</dt>
        <dd>{usage.workflowsConsumed} of {usage.workflowAllowance}</dd>
      </div>
      <div>
        <dt className="text-sm font-medium">Workflow executions reserved</dt>
        <dd>{usage.workflowsReserved}</dd>
      </div>
      <div>
        <dt className="text-sm font-medium">AI credits available</dt>
        <dd>{usage.aiCreditsAvailable} of {usage.aiCreditAllowance}</dd>
      </div>
      {usage.periodStart && <div><dt className="text-sm font-medium">Billing period starts</dt><dd>{new Date(usage.periodStart).toLocaleDateString()}</dd></div>}
      <div className="sm:col-span-2"><dt className="text-sm font-medium">How usage is counted</dt>
        <dd>Workflow executions and AI credits use separate balances. Reserved units are held for admitted work until it completes or the hold is released.</dd></div>
      {usage.periodEnd && <div>
        <dt className="text-sm font-medium">Billing period ends</dt>
        <dd>{new Date(usage.periodEnd).toLocaleDateString()}</dd>
      </div>}
    </dl>
  );
}
