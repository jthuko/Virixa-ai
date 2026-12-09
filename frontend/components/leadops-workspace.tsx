import { useEffect, useState, type FormEvent, type ReactNode } from "react";
import { apiRequest, authenticatedMutation } from "../lib/auth";

type Workflow = { id: string; name: string; status: string };
type WorkflowMember = { accountId: string; email: string | null; role: string };
type Lead = { id: string; fullName: string; email: string | null; companyName: string | null; status: string; qualificationScore: number | null };
type Execution = { id: string; workflowVersionId: string; triggerType: string; status: string; correlationId: string };
type LeadDetails = { lead: Lead; activities: { activityType: string; description: string; workflowExecutionId: string | null }[] };
type ExecutionDetails = {
  execution: Execution & { errorMessage: string | null };
  approvals: { id: string; status: string; decisionReason: string | null }[];
  retryHistory: { attempt: number; reason: string; nextAttemptAt: string }[];
  usage: { workflowUnits: number; aiCredits: number; costUsd: number } | null; steps: { name: string; attemptNumber: number; status: string }[]; decisions: { evaluations: { Field: string; Operator: string; Priority: number; Matched: boolean }[]; score: number; assignmentPriority: number | null; aiRequired: boolean } | null };

const inputClass = "w-full rounded-lg border border-slate-300 bg-white px-3 py-2";
const buttonClass = "rounded-lg bg-sky-700 px-4 py-2 font-semibold text-white disabled:opacity-60";

function Field({ label, children }: { label: string; children: ReactNode }) {
  return <label className="grid gap-1 text-sm font-medium">{label}{children}</label>;
}

function useLeadOpsData<T>(path: string | null) {
  const [result, setResult] = useState<{ path: string; data?: T; error?: boolean }>();
  useEffect(() => {
    if (!path) return;
    const abort = new AbortController();
    void apiRequest(path, { signal: abort.signal })
      .then(async response => {
        if (!response.ok) throw new Error();
        const data: T = await response.json();
        if (!abort.signal.aborted) setResult({ path, data });
      })
      .catch(() => {
        if (!abort.signal.aborted) setResult({ path, error: true });
      });
    return () => abort.abort();
  }, [path]);
  return result?.path === path ? result : undefined;
}

export type LeadOpsView = "workflows" | "leads" | "executions" | "approvals" | "overview" | "schedules" | "integrations";

export function LeadOpsWorkspace({ id, role, view }: { id: string; role: string; view: LeadOpsView }) {
  const root = `/api/organizations/${id}/leadops`;
  if (view === "overview") return <Overview root={root} />;
  if (view === "integrations") return <Integrations root={root} />;
  if (view === "schedules") return <Schedules root={root} canManage={role === "Owner" || role === "Administrator"} />;
  if (view === "workflows") return <Workflows organizationId={id} root={root} canManage={role === "Owner" || role === "Administrator"} />;
  if (view === "leads") return <Leads root={root} />;
  if (view === "approvals") return <Approvals root={root} />;
  return <Executions root={root} />;
}

function Workflows({ organizationId, root, canManage }: { organizationId: string; root: string; canManage: boolean }) {
  const members = useLeadOpsData<WorkflowMember[]>(canManage ? `/api/organizations/${organizationId}/members` : null);
  const [requiresApproval, setRequiresApproval] = useState(false);
  const memberOptions = members?.data?.map(member => (
    <option key={member.accountId} value={member.accountId}>
      {member.email ?? member.accountId} ({member.role})
    </option>
  ));
  const [revision, setRevision] = useState(0);
  const workflows = useLeadOpsData<Workflow[]>(`${root}/workflows?v=${revision}`);
  const [status, setStatus] = useState("");
  const [saving, setSaving] = useState(false);

  async function publish(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const fields = new FormData(form);
    const name = String(fields.get("name")).trim();
    const domain = String(fields.get("domain")).trim();
    const assignee = String(fields.get("assignee")).trim();
    const workflowId = String(fields.get("workflowId"));
    const threshold = Number(fields.get("threshold"));
    setSaving(true);
    setStatus("");
    try {
      const response = await authenticatedMutation(`${root}/workflows`, {
        name, workflowId: workflowId || null, qualificationThreshold: threshold,
        requiresApproval, approvalAccountId: requiresApproval ? fields.get("approver") || null : null,
        qualification: domain ? [{ field: "emailDomain", operator: "equals", value: domain, points: threshold, priority: 1 }] : [],
        assignments: assignee ? [{ accountId: assignee, minimumScore: threshold, priority: 1 }] : [],
      });
      if (!response.ok) {
        setStatus(response.status === 402 ? "An active paid subscription is required." : "Workflow publication failed. Check the configuration and allowance.");
        return;
      }
      setRevision(value => value + 1);
      form.reset();
      setRequiresApproval(false);
      setStatus("Workflow version published.");
    } catch {
      setStatus("Workflow service is unavailable.");
    } finally {
      setSaving(false);
    }
  }

  return <div className="grid gap-6">
    {workflows?.error ? <p role="alert">Workflows could not be loaded.</p> : !workflows?.data ? <p role="status">Loading workflows…</p>
      : workflows.data.length === 0 ? <p>No LeadOps workflows are published.</p>
      : <ul className="divide-y rounded-xl border border-slate-200 bg-white px-5">{workflows.data.map(item =>
        <li key={item.id} className="flex justify-between gap-3 py-3"><span>{item.name}</span><span>{item.status}</span></li>)}</ul>}
    {canManage && <form onSubmit={publish} className="grid gap-3 rounded-xl border border-slate-200 bg-white p-5 sm:grid-cols-2">
      <h2 className="text-lg font-semibold sm:col-span-2">Publish a LeadOps workflow</h2>
      <Field label="Workflow">
        <select name="workflowId" className={inputClass}><option value="">New workflow</option>
          {workflows?.data?.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}</select>
      </Field>
      <Field label="Name"><input className={inputClass} name="name" maxLength={200} required /></Field>
      <Field label="Qualifying email domain"><input className={inputClass} name="domain" placeholder="example.com" maxLength={200} /></Field>
      <Field label="Qualification threshold"><input className={inputClass} name="threshold" type="number" min={1} max={200} defaultValue={10} required /></Field>
      <Field label="Assign qualified leads to">
        <select name="assignee" className={inputClass} disabled={!members?.data}>
          <option value="">Leave unassigned</option>
          {memberOptions}
        </select>
      </Field>
      <label className="flex items-center gap-2 text-sm font-medium sm:col-span-2">
        <input type="checkbox" checked={requiresApproval} onChange={event => setRequiresApproval(event.target.checked)} />
        Require human approval
      </label>
      {requiresApproval && <Field label="Approver">
        <select name="approver" className={inputClass} disabled={!members?.data}>
          <option value="">Any organization owner or administrator</option>
          {memberOptions}
        </select>
      </Field>}
      {members?.error ? <p role="alert" className="sm:col-span-2">Members could not be loaded. Reload this page to try again.</p>
        : !members?.data && <p role="status" className="sm:col-span-2">Loading organization members…</p>}
      <div className="flex items-end"><button type="submit" disabled={saving || !members?.data} className={buttonClass}>Publish</button></div>
      {status && <p role="status" className="sm:col-span-2">{status}</p>}
    </form>}
  </div>;
}

function Leads({ root }: { root: string }) {
  const [search, setSearch] = useState("");
  const [filter, setFilter] = useState("");
  const [page, setPage] = useState(1);
  const [revision, setRevision] = useState(0);
  const [selected, setSelected] = useState<string>();
  const [status, setStatus] = useState("");
  const [saving, setSaving] = useState(false);
  const [intakeKey, setIntakeKey] = useState<string>();
  const leads = useLeadOpsData<Lead[]>(`${root}/leads?search=${encodeURIComponent(search)}&status=${filter}&page=${page}&v=${revision}`);
  const details = useLeadOpsData<LeadDetails>(selected ? `${root}/leads/${selected}` : null);
  const workflows = useLeadOpsData<Workflow[]>(`${root}/workflows`);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const fields = new FormData(form);
    const workflowId = String(fields.get("workflowId"));
    const key = intakeKey ?? crypto.randomUUID();
    setIntakeKey(key);
    setStatus("");
    setSaving(true);
    try {
      const response = await authenticatedMutation(`${root}/workflows/${workflowId}/leads`, {
        name: String(fields.get("name")), email: String(fields.get("email")) || null,
        company: String(fields.get("company")) || null, message: String(fields.get("message")) || null,
        phone: String(fields.get("phone")) || null, region: String(fields.get("region")) || null,
        service: String(fields.get("service")) || null,
      }, "POST", { "Idempotency-Key": key });
      if (!response.ok) {
        setStatus(response.status === 402 ? "An active paid subscription is required." :
          response.status === 409 ? "The request conflicts with a previous submission or your allowance is exhausted." : "Lead could not be submitted.");
        return;
      }
      const result: { leadId: string; duplicate: boolean } = await response.json();
      setSelected(result.leadId);
      setRevision(value => value + 1);
      setIntakeKey(undefined);
      form.reset();
      setStatus(result.duplicate ? "An existing lead matched." : "Lead captured.");
    } catch {
      setStatus("Lead service is unavailable. Retry using the same details.");
    } finally {
      setSaving(false);
    }
  }

  return <div className="grid gap-6">
    {(workflows?.data?.length ?? 0) > 0 && <form onSubmit={submit} onInput={() => { if (!saving) setIntakeKey(undefined); }}
      className="grid gap-3 rounded-xl border border-slate-200 bg-white p-5 sm:grid-cols-2">
      <h2 className="text-lg font-semibold sm:col-span-2">Add a lead</h2>
      <Field label="Workflow"><select className={inputClass} name="workflowId" required>{workflows?.data?.map(item =>
        <option key={item.id} value={item.id}>{item.name}</option>)}</select></Field>
      <Field label="Name"><input className={inputClass} name="name" maxLength={200} required /></Field>
      <Field label="Email"><input className={inputClass} name="email" type="email" maxLength={320} /></Field>
      <Field label="Phone"><input className={inputClass} name="phone" type="tel" maxLength={50} /></Field>
      <Field label="Company"><input className={inputClass} name="company" maxLength={200} /></Field>
      <Field label="Region"><input className={inputClass} name="region" maxLength={100} /></Field>
      <Field label="Requested service"><input className={inputClass} name="service" maxLength={100} /></Field>
      <Field label="Message"><textarea className={inputClass} name="message" maxLength={4000} /></Field>
      <div><button type="submit" disabled={saving} className={buttonClass}>Capture lead</button></div>
      {status && <p role="status">{status}</p>}
    </form>}
    <div className="grid gap-3 sm:grid-cols-2">
      <Field label="Search leads"><input className={inputClass} maxLength={200} value={search}
        onChange={event => { setSearch(event.target.value); setPage(1); }} /></Field>
      <Field label="Lead status"><select className={inputClass} value={filter}
        onChange={event => { setFilter(event.target.value); setPage(1); }}>
        <option value="">All statuses</option><option value="Qualified">Qualified</option>
        <option value="Assigned">Assigned</option><option value="NeedsReview">Needs review</option>
      </select></Field>
    </div>
    {leads?.error ? <p role="alert">Leads could not be loaded.</p> : !leads?.data ? <p role="status">Loading leads…</p>
      : leads.data.length === 0 ? <p>No leads found.</p>
      : <ul className="divide-y rounded-xl border border-slate-200 bg-white px-5">{leads.data.map(lead =>
        <li key={lead.id} className="flex flex-wrap justify-between gap-3 py-3">
          <button className="font-semibold text-sky-700 hover:underline" onClick={() => setSelected(lead.id)}>{lead.fullName}</button>
          <span>{lead.status} · {lead.qualificationScore ?? "Unscored"}</span>
        </li>)}</ul>}
    <nav className="flex gap-4 text-sm" aria-label="Lead pages">
      <button disabled={page === 1} onClick={() => setPage(value => value - 1)} className="text-sky-700 disabled:text-slate-400">Previous</button>
      <span>Page {page}</span>
      <button disabled={(leads?.data?.length ?? 0) < 25} onClick={() => setPage(value => value + 1)}
        className="text-sky-700 disabled:text-slate-400">Next</button>
    </nav>
    {selected && (details?.error ? <p role="alert">Lead details could not be loaded.</p> : !details?.data ? <p role="status">Loading lead details…</p>
      : <section className="rounded-xl border border-slate-200 bg-white p-5">
        <h2 className="text-lg font-semibold">{details.data.lead.fullName}</h2>
        <p>{details.data.lead.email ?? details.data.lead.companyName ?? details.data.lead.status}</p>
        <h3 className="mt-4 font-semibold">Activity</h3>
        <ul className="space-y-2 text-sm">{details.data.activities.map((activity, index) =>
          <li key={index}>{activity.description}{activity.workflowExecutionId && <span className="block break-all text-slate-500">Execution {activity.workflowExecutionId}</span>}</li>)}</ul>
      </section>)}
  </div>;
}

function Executions({ root }: { root: string }) {
  const [selected, setSelected] = useState<string>();
  const result = useLeadOpsData<Execution[]>(`${root}/executions`);
  const details = useLeadOpsData<ExecutionDetails>(selected ? `${root}/executions/${selected}` : null);

  if (result?.error) return <p role="alert">Executions could not be loaded.</p>;
  if (!result?.data) return <p role="status">Loading executions…</p>;
  if (result.data.length === 0) return <p>No workflow executions yet.</p>;

  return <div className="grid gap-4">
    <ul className="divide-y rounded-xl border border-slate-200 bg-white px-5">{result.data.map(execution =>
      <li key={execution.id} className="flex flex-wrap justify-between gap-3 py-3">
        <button onClick={() => setSelected(execution.id)} className="break-all text-left font-semibold text-sky-700 hover:underline">{execution.id}</button>
        <span>{execution.triggerType} · {execution.status}</span>
      </li>)}</ul>
    {selected && (details?.error ? <p role="alert">Execution details could not be loaded.</p> : !details?.data ? <p role="status">Loading execution details…</p>
      : <section className="space-y-3 rounded-xl border border-slate-200 bg-white p-5">
        <h2 className="text-lg font-semibold">Execution details</h2>
        <p className="break-all text-sm">Version {details.data.execution.workflowVersionId}</p>
        <p className="break-all text-sm">Correlation {details.data.execution.correlationId}</p>
        <p>{details.data.execution.triggerType} · {details.data.execution.status}</p>
        {details.data.execution.errorMessage && <p role="status">Failure code {details.data.execution.errorMessage}</p>}
        {details.data.usage && <p>
          Workflow units used {details.data.usage.workflowUnits} · AI credits used {details.data.usage.aiCredits}
        </p>}
        {details.data.approvals.length > 0 && <ul aria-label="Approval outcomes">
          {details.data.approvals.map(approval => <li key={approval.id}>
            Approval {approval.status}{approval.decisionReason && <span> · {approval.decisionReason}</span>}
          </li>)}
        </ul>}
        {details.data.retryHistory.length > 0 && <ul aria-label="Retry history">
          {details.data.retryHistory.map(retry => <li key={retry.attempt}>
            Attempt {retry.attempt} · {retry.reason} · Retry {new Date(retry.nextAttemptAt).toLocaleString()}
          </li>)}
        </ul>}
        <ul>{details.data.steps.map(step => <li key={step.name + step.attemptNumber}>{step.name} · {step.status} · Attempt {step.attemptNumber}</li>)}</ul>
        {details.data.decisions && <>
          <p>Qualification score {details.data.decisions.score}. {details.data.decisions.aiRequired ? "AI required." : "Deterministic evaluation."}</p>
          <p>{details.data.decisions.assignmentPriority === null ? "No assignment rule matched." : `Assignment rule priority ${details.data.decisions.assignmentPriority} matched.`}</p>
          <ul className="text-sm">{details.data.decisions.evaluations.map(rule =>
            <li key={rule.Priority}>{rule.Field} · {rule.Operator} · {rule.Matched ? "Matched" : "No match"}</li>)}</ul>
        </>}
      </section>)}
  </div>;
}


function Approvals({ root }: { root: string }) {
  type Approval = { id: string; workflowExecutionId: string; status: string; assignedToUserId: string | null; expiresAt: string; decisionReason: string | null };
  const [revision, setRevision] = useState(0);
  const [status, setStatus] = useState("");
  const [saving, setSaving] = useState<string>();
  const approvals = useLeadOpsData<Approval[]>(`${root}/approvals?v=${revision}`);

  async function decide(event: FormEvent<HTMLFormElement>, approvalId: string) {
    event.preventDefault();
    const values = new FormData(event.currentTarget);
    setSaving(approvalId);
    setStatus("");
    try {
      const response = await authenticatedMutation(`${root}/approvals/${approvalId}/decision`, {
        reason: String(values.get("reason")), decision: String(values.get("decision")),
      });
      if (!response.ok) {
        setStatus(response.status === 402 ? "Approval requires an active paid subscription." : "Decision could not be recorded.");
      } else {
        setStatus("Decision recorded.");
      }
      setRevision(value => value + 1);
    } catch {
      setStatus("Approval service is unavailable.");
    } finally {
      setSaving(undefined);
    }
  }

  if (approvals?.error) return <p role="alert">Approvals could not be loaded.</p>;
  if (!approvals?.data) return <p role="status">Loading approvals…</p>;
  if (approvals.data.length === 0) return <p>No approvals found.</p>;

  return <div className="grid gap-4">
    {status && <p role="status">{status}</p>}
    {approvals.data.map(item => <section key={item.id} className="space-y-2 rounded-xl border border-slate-200 bg-white p-5">
      <h2 className="font-semibold">{item.status}</h2>
      <p className="break-all text-sm text-slate-600">Execution {item.workflowExecutionId}</p>
      {item.decisionReason && <p>{item.decisionReason}</p>}
      {item.status === "Pending" && <>
        <p className="text-sm">Expires {new Date(item.expiresAt).toLocaleString()}</p>
        <form onSubmit={event => void decide(event, item.id)} className="grid gap-3 sm:grid-cols-2">
          <Field label="Decision"><select className={inputClass} name="decision">
            <option value="Approved">Approve</option><option value="Rejected">Reject</option>
          </select></Field>
          <Field label="Reason"><input className={inputClass} name="reason" required maxLength={1000} /></Field>
          <div><button className={buttonClass} disabled={saving !== undefined} type="submit">Record decision</button></div>
        </form>
      </>}
    </section>)}
  </div>;
}

type Overview = { leads: number; workflows: number; pendingApprovals: number; executions: { status: string; count: number }[] };
type IntegrationStatus = { webhook: boolean; websiteForm: boolean; privateDispatch: boolean; simulatedAi: boolean };
type Schedule = {
  id: string; name: string; workflowId: string; isActive: boolean; zone: string; localTime: string;
  missedPolicy: string; overlapPolicy: string; nextRunAt: string | null;
  lead: { name: string; email: string | null; phone: string | null } | null;
};
type ScheduleHistory = { occurrences: { occurrence: string; outcome: string; executionId: string | null }[]; executions: Execution[] };

function Overview({ root }: { root: string }) {
  const data = useLeadOpsData<Overview>(root + "/overview");
  if (data?.error) return <p role="alert">Overview could not be loaded.</p>;
  if (!data?.data) return <p role="status">Loading organization overview…</p>;
  return <div className="space-y-5">
    <dl className="grid gap-4 sm:grid-cols-3">
      {([["Leads", data.data.leads], ["Active workflows", data.data.workflows], ["Pending approvals", data.data.pendingApprovals]] as const).map(([label, value]) =>
        <div key={label} className="rounded-xl border border-slate-200 bg-white p-4">
          <dt>{label}</dt><dd className="mt-1 text-2xl font-semibold text-sky-700">{value.toLocaleString()}</dd>
        </div>)}
    </dl>
    <h2 className="font-semibold">Workflow executions</h2>
    {data.data.executions.length === 0 ? <p>No executions yet.</p> :
      <ul className="divide-y rounded-xl border border-slate-200 bg-white px-4">{data.data.executions.map(item =>
        <li key={item.status} className="flex justify-between gap-4 py-2"><span>{item.status}</span><span>{item.count.toLocaleString()}</span></li>)}</ul>}
  </div>;
}

function Integrations({ root }: { root: string }) {
  const result = useLeadOpsData<IntegrationStatus>(root + "/integrations");
  if (result?.error) return <p role="alert">Integration status could not be loaded.</p>;
  if (!result?.data) return <p role="status">Loading integration status…</p>;
  const rows = [
    ["Signed webhook", result.data.webhook ? "Configured" : "Requires a signing key"],
    ["Signed website form", result.data.websiteForm ? "Configured" : "Requires a signing key"],
    ["Private n8n", result.data.privateDispatch ? "Configured" : "Unavailable for this organization"],
    ["AI assistance", result.data.simulatedAi ? "Development simulator available" : "Unavailable"],
  ];
  return <dl className="divide-y rounded-xl border border-slate-200 bg-white px-4">{rows.map(([name, status]) =>
    <div key={name} className="flex flex-wrap justify-between gap-2 py-3"><dt className="font-medium">{name}</dt><dd>{status}</dd></div>)}</dl>;
}

function Schedules({ root, canManage }: { root: string; canManage: boolean }) {
  const [revision, setRevision] = useState(0);
  const [editing, setEditing] = useState<string>();
  const [selected, setSelected] = useState<string>();
  const [message, setMessage] = useState("");
  const [saving, setSaving] = useState(false);
  const result = useLeadOpsData<Schedule[]>(root + "/schedules?v=" + revision);
  const workflows = useLeadOpsData<Workflow[]>(canManage ? root + "/workflows" : null);
  const history = useLeadOpsData<ScheduleHistory>(selected ? root + "/schedules/" + selected + "/history?v=" + revision : null);
  const schedule = result?.data?.find(item => item.id === editing);

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const fields = new FormData(form);
    const value = (key: string) => String(fields.get(key) ?? "");
    setSaving(true);
    setMessage("");
    try {
      const response = await authenticatedMutation(root + "/schedules" + (editing ? "/" + editing : ""), {
        name: value("name"), workflowId: value("workflow"), timeZone: value("zone"), localTime: value("time"),
        missedPolicy: value("missed"), overlapPolicy: value("overlap"), active: fields.has("active"),
        lead: { ...schedule?.lead, name: value("leadName"), email: value("leadEmail") || null, phone: value("leadPhone") || null }
      }, editing ? "PUT" : "POST");
      if (!response.ok) {
        setMessage(response.status === 402 ? "An active paid subscription is required." :
          response.status === 409 ? "That schedule name is already used or capacity was reached." : "Schedule could not be saved.");
        return;
      }
      setEditing(undefined);
      form.reset();
      setRevision(current => current + 1);
      setMessage("Schedule saved.");
    } catch {
      setMessage("Schedule service is unavailable.");
    } finally {
      setSaving(false);
    }
  }

  if (result?.error) return <p role="alert">Schedules could not be loaded.</p>;
  if (!result?.data) return <p role="status">Loading schedules…</p>;
  return <div className="grid gap-5">
    {result.data.length === 0 ? <p>No schedules yet.</p> : <ul className="divide-y rounded-xl border border-slate-200 bg-white px-4">
      {result.data.map(item => <li className="flex flex-wrap justify-between gap-3 py-3" key={item.id}>
        <div><p className="font-semibold">{item.name}</p><p className="text-sm">
          {item.localTime.slice(0, 5)} {item.zone} · {item.nextRunAt ? "Next " + new Date(item.nextRunAt).toLocaleString() : "Inactive"}
        </p></div>
        <div className="flex gap-4">
          {canManage && <button type="button" className="text-sky-700 underline" onClick={() => setEditing(item.id)}>Edit</button>}
          <button type="button" className="text-sky-700 underline" onClick={() => setSelected(item.id)}>History</button>
        </div>
      </li>)}
    </ul>}
    {selected && <section className="rounded-xl border border-slate-200 bg-white p-4">
      <h2 className="font-semibold">Schedule history</h2>
      {history?.error ? <p role="alert">History could not be loaded.</p> : !history?.data ? <p role="status">Loading history…</p> :
        history.data.occurrences.length === 0 ? <p>No past occurrences.</p> :
          <ul>{history.data.occurrences.map(item => <li key={item.occurrence}>
            {new Date(item.occurrence).toLocaleString()} · {history.data?.executions.find(row => row.id === item.executionId)?.status ?? item.outcome}
          </li>)}</ul>}
    </section>}
    {canManage && <form key={editing ?? "new"} onSubmit={save} className="grid gap-3 rounded-xl border border-slate-200 bg-white p-4 sm:grid-cols-2">
      <h2 className="font-semibold sm:col-span-2">{schedule ? "Edit schedule" : "New daily schedule"}</h2>
      <Field label="Schedule name"><input name="name" required maxLength={160} defaultValue={schedule?.name} className={inputClass} /></Field>
      <Field label="Workflow"><select name="workflow" required defaultValue={schedule?.workflowId ?? ""} className={inputClass}>
        <option value="" disabled>Select a workflow</option>
        {workflows?.data?.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}
      </select></Field>
      <Field label="Local time"><input type="time" name="time" required defaultValue={schedule?.localTime.slice(0, 5) ?? "09:00"} className={inputClass} /></Field>
      <Field label="Time zone"><input name="zone" required maxLength={100} defaultValue={schedule?.zone ?? Intl.DateTimeFormat().resolvedOptions().timeZone} className={inputClass} /></Field>
      <Field label="Missed occurrences"><select name="missed" defaultValue={schedule?.missedPolicy ?? "Skip"} className={inputClass}>
        <option value="Skip">Skip missed occurrences</option><option value="RunOnce">Run once after recovery</option>
      </select></Field>
      <Field label="Overlapping occurrences"><select name="overlap" defaultValue={schedule?.overlapPolicy ?? "Skip"} className={inputClass}>
        <option value="Skip">Skip while an earlier execution is open</option><option value="Allow">Allow overlap</option>
      </select></Field>
      <Field label="Lead name"><input name="leadName" required defaultValue={schedule?.lead?.name} maxLength={200} className={inputClass} /></Field>
      <Field label="Lead email"><input name="leadEmail" type="email" defaultValue={schedule?.lead?.email ?? ""} maxLength={320} className={inputClass} /></Field>
      <Field label="Lead phone"><input name="leadPhone" type="tel" defaultValue={schedule?.lead?.phone ?? ""} maxLength={50} className={inputClass} /></Field>
      <label className="flex items-center gap-2"><input name="active" type="checkbox" defaultChecked={schedule?.isActive ?? true} /> Active</label>
      <div className="flex flex-wrap items-center gap-3 sm:col-span-2">
        <button type="submit" className={buttonClass} disabled={saving || !workflows?.data?.length}>Save schedule</button>
        {editing && <button type="button" className="underline" onClick={() => setEditing(undefined)}>New schedule</button>}
      </div>
      {message && <p role="status" className="sm:col-span-2">{message}</p>}
    </form>}
  </div>;
}

export function OrganizationProfile({ id, canManage, onNameChange }: { id: string; canManage: boolean; onNameChange: (name: string) => void }) {
  const path = "/api/organizations/" + id + "/settings";
  const [revision, setRevision] = useState(0);
  const [message, setMessage] = useState("");
  const [saving, setSaving] = useState(false);
  const result = useLeadOpsData<{ name: string; timeZone: string }>(path + "?v=" + revision);
  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    setSaving(true);
    setMessage("");
    try {
      const response = await authenticatedMutation(path, { name: data.get("name"), timeZone: data.get("zone") }, "PATCH");
      if (!response.ok) { setMessage("Organization settings could not be saved. Check the name and time zone."); return; }
      const updated = await response.json();
      onNameChange(updated.name);
      setMessage("Organization settings saved.");
      setRevision(current => current + 1);
    } catch {
      setMessage("Organization settings service is unavailable.");
    } finally {
      setSaving(false);
    }
  }
  if (result?.error) return <p role="alert">Organization settings could not be loaded.</p>;
  if (!result?.data) return <p role="status">Loading organization settings…</p>;
  if (!canManage) return <p>{result.data.name} · {result.data.timeZone}</p>;
  return <form key={revision} onSubmit={save} className="mb-5 grid gap-3 rounded-xl border border-slate-200 bg-white p-4 sm:grid-cols-2">
    <Field label="Organization name"><input name="name" className={inputClass} required maxLength={200} defaultValue={result.data.name} /></Field>
    <Field label="Organization time zone"><input name="zone" className={inputClass} required maxLength={100} defaultValue={result.data.timeZone} /></Field>
    <div><button className={buttonClass} disabled={saving}>Save settings</button></div>
    {message && <p role="status">{message}</p>}
  </form>;
}
