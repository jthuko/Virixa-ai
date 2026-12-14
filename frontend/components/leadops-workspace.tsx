import { Link, useSearchParams } from "react-router-dom";
import { retryLeadAdmission } from "../lib/lead-admission";
import { useEffect, useRef, useState, type FormEvent, type ReactNode } from "react";
import { apiRequest, authenticatedMutation } from "../lib/auth";

type Workflow = { id: string; name: string; status: string };
type WorkflowMember = { accountId: string; email: string | null; role: string };
type Lead = { id: string; fullName: string; email: string | null; companyName: string | null; status: string; qualificationScore: number | null };
type Execution = { id: string; workflowName?: string; createdAt?: string; workflowVersionId: string; triggerType: string; status: string; correlationId: string };
type LeadDetails = { lead: Lead & { phone: string | null; message: string | null; assignedToUserId: string | null; updatedAt: string }; assignee: string | null; activities: { activityType: string; description: string; workflowExecutionId: string | null; createdAt: string }[] };
type ExecutionDetails = {
  execution: Execution & { errorMessage: string | null; startedAt: string | null; completedAt: string | null };
  approvals: { id: string; status: string; decisionReason: string | null }[];
  retryHistory: { attempt: number; reason: string; nextAttemptAt: string }[];
  usage: { workflowUnits: number; aiCredits: number; costUsd: number } | null; steps: { name: string; attemptNumber: number; status: string }[]; decisions: { evaluations: { Field: string; Operator: string; Priority: number; Matched: boolean }[]; score: number; assignmentPriority: number | null; aiRequired: boolean; aiDecision?: { Reason: string; Analysis: { Category: string; Summary: string; RequestedService: string | null } | null } } | null };

const inputClass = "virixa-input";
const buttonClass = "virixa-button";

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

export type LeadOpsView = "workflows" | "leads" | "executions" | "approvals" | "overview" | "schedules" | "integrations" | "onboarding" | "notifications";

export function LeadOpsWorkspace({ id, role, view }: { id: string; role: string; view: LeadOpsView }) {
  const root = `/api/organizations/${id}/leadops`;
  if (view === "onboarding") return <Onboarding root={root} canManage={role === "Owner" || role === "Administrator"} />;
  if (view === "notifications") return <Notifications root={root} />;
  if (view === "overview") return <Overview root={root} />;
  if (view === "integrations") return <Integrations root={root} />;
  if (view === "schedules") return <Schedules root={root} canManage={role === "Owner" || role === "Administrator"} />;
  if (view === "workflows") return <Workflows organizationId={id} root={root} canManage={role === "Owner" || role === "Administrator"} />;
  if (view === "leads") return <Leads root={root} canManage={role === "Owner" || role === "Administrator"} />;
  if (view === "approvals") return <Approvals root={root} />;
  return <Executions root={root} />;
}


type QualificationRule = { field: string; operator: string; value: string | null; points: number; priority: number };
type AssignmentRule = { accountId: string; minimumScore: number | null; service: string | null; region: string | null; priority: number };
type WorkflowConfig = {
  name: string; qualificationThreshold: number; qualification: QualificationRule[]; assignments: AssignmentRule[];
  requiresApproval: boolean; approvalAccountId: string | null; useAiForAmbiguousLeads: boolean; usePrivateOrchestration: boolean;
};
const qualificationFields = ["emailDomain", "company", "source", "region", "service", "budget", "urgency", "message", "email", "phone", "name"];
const qualificationOperators = ["equals", "contains", "present", "minimum"];

function Workflows({ organizationId, root, canManage }: { organizationId: string; root: string; canManage: boolean }) {
  const [selected, setSelected] = useState("");
  const [revision, setRevision] = useState(0);
  const [status, setStatus] = useState("");
  const workflows = useLeadOpsData<Workflow[]>(root + "/workflows?v=" + revision);
  const members = useLeadOpsData<WorkflowMember[]>(canManage ? "/api/organizations/" + organizationId + "/members" : null);
  const config = useLeadOpsData<WorkflowConfig>(canManage && selected ? root + "/workflows/" + selected + "?v=" + revision : null);
  const draft = useLeadOpsData<{ draft: WorkflowConfig | null }>(canManage
    ? root + "/workflows/draft?v=" + revision + (selected ? "&workflowId=" + selected : "") : null);
  const [updating, setUpdating] = useState(false);
  async function changeActivation(item: Workflow) {
    setUpdating(true);
    try {
      const result = await authenticatedMutation(root + "/workflows/" + item.id + "/activation", { active: item.status !== "Active" }, "PUT");
      if (!result.ok) {
        setStatus(result.status === 402 ? "An active subscription is required to resume a workflow." : "Workflow status could not be changed.");
        return;
      }
      setRevision(current => current + 1);
      setStatus(item.status === "Active" ? "Workflow paused." : "Workflow resumed.");
    } catch { setStatus("Workflow service is unavailable."); }
    finally { setUpdating(false); }
  }
  return <div className="grid gap-5">
    {workflows?.error ? <p role="alert">Workflows could not be loaded.</p> : !workflows?.data ? <p role="status">Loading workflows…</p> :
      workflows.data.length === 0 ? <p>No LeadOps workflows are published.</p> :
        <ul className="divide-y rounded-xl border border-slate-200 bg-white px-5">{workflows.data.map(item =>
          <li key={item.id} className="flex flex-wrap items-center justify-between gap-3 py-3">
            <span>{item.name}</span><span>{item.status}</span>
            {canManage && ["Active", "Paused"].includes(item.status) && <button type="button" className="virixa-button-secondary"
              disabled={updating} onClick={() => void changeActivation(item)}>{item.status === "Active" ? "Pause" : "Resume"}</button>}
          </li>)}</ul>}
    {canManage && <>
      <Field label="Workflow to configure"><select className={inputClass} value={selected} onChange={event => {
        setSelected(event.target.value); setStatus("");
      }}>
        <option value="">New workflow</option>
        {workflows?.data?.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}
      </select></Field>
      {selected && config?.error ? <p role="alert">Workflow configuration could not be loaded.</p> :
        members?.error ? <p role="alert">Organization members could not be loaded.</p> :
          draft?.error ? <p role="alert">Workflow draft could not be loaded.</p> :
          !members?.data || !draft?.data || (selected && !config?.data) ? <p role="status">Loading workflow settings…</p> :
            <WorkflowEditor key={selected + ":" + revision} root={root} selected={selected} config={draft.data.draft ?? config?.data}
              members={members.data} onSaved={() => { setRevision(value => value + 1); setStatus("Workflow version published."); }} />}
      {status && <p role="status">{status}</p>}
    </>}
  </div>;
}

function WorkflowEditor({ root, selected, config, members, onSaved }: {
  root: string; selected: string; config?: WorkflowConfig; members: WorkflowMember[]; onSaved: () => void;
}) {
  const [approval, setApproval] = useState(config?.requiresApproval ?? false);
  const [rules, setRules] = useState(() => (config?.qualification ?? []).map((_, index) => index + 1));
  const [assignments, setAssignments] = useState(() => (config?.assignments ?? []).map((_, index) => index + 1));
  const [status, setStatus] = useState("");
  const [saving, setSaving] = useState(false);
  const people = members.map(member => <option key={member.accountId} value={member.accountId}>{member.email ?? member.accountId} ({member.role})</option>);

  const [sample, setSample] = useState<{ evaluations: { field: string; priority: number; matched: boolean; points: number }[]; score: number; assigneeId: string | null; status: string }>();
  const [evaluating, setEvaluating] = useState(false);

  function configuration(fields: FormData) {
    const text = (name: string) => String(fields.get(name) ?? "").trim();
    return {
      name: text("name"), workflowId: selected || null, qualificationThreshold: Number(text("threshold")), requiresApproval: approval,
      approvalAccountId: approval ? text("approver") || null : null,
      qualification: rules.map(id => ({
        field: text("field" + id), operator: text("operator" + id), value: text("value" + id) || null,
        points: Number(text("points" + id)), priority: Number(text("rulePriority" + id)),
      })),
      assignments: assignments.map(id => ({
        accountId: text("account" + id), minimumScore: text("score" + id) ? Number(text("score" + id)) : null,
        service: text("service" + id) || null, region: text("region" + id) || null, priority: Number(text("assignPriority" + id)),
      })),
      useAiForAmbiguousLeads: fields.has("ai"), usePrivateOrchestration: approval && fields.has("n8n"),
    };
  }

  async function evaluate(form: HTMLFormElement | null) {
    if (!form?.reportValidity()) return;
    const fields = new FormData(form);
    const value = (key: string) => String(fields.get(key) ?? "").trim() || null;
    setEvaluating(true);
    setSample(undefined);
    setStatus("");
    try {
      const response = await authenticatedMutation(root + "/workflows/evaluate", {
        configuration: configuration(fields), source: value("sampleSource"),
        lead: {
          name: "Synthetic inquiry", email: value("sampleEmail"), service: value("sampleService"),
          region: value("sampleRegion"), budget: value("sampleBudget") ? Number(value("sampleBudget")) : null,
          message: value("sampleMessage"),
        }
      });
      if (!response.ok) { setStatus("Check the sample fields and rule configuration."); return; }
      setSample(await response.json());
    } catch { setStatus("The sample evaluator is unavailable."); }
    finally { setEvaluating(false); }
  }

  async function saveDraft(form: HTMLFormElement | null) {
    if (!form?.reportValidity()) return;
    setSaving(true);
    setStatus("");
    try {
      const response = await authenticatedMutation(root + "/workflows/draft", configuration(new FormData(form)), "PUT");
      setStatus(response.ok ? "Draft saved for this organization." : "Draft could not be saved. Check your rules.");
    } catch { setStatus("Draft service is unavailable."); }
    finally { setSaving(false); }
  }

  async function publish(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const fields = new FormData(event.currentTarget);
    setSaving(true);
    setStatus("");
    try {
      const response = await authenticatedMutation(root + "/workflows", configuration(fields));
      if (!response.ok) {
        setStatus(response.status === 402 ? "An active paid subscription is required." : "Publication failed. Check required rule values, distinct priorities and available integrations.");
        return;
      }
      onSaved();
    } catch { setStatus("Workflow service is unavailable."); }
    finally { setSaving(false); }
  }

  return <form onSubmit={publish} className="grid gap-4 rounded-xl border border-slate-200 bg-white p-4">
    <h2 className="text-lg font-semibold">{selected ? "Publish a new version" : "Publish a LeadOps workflow"}</h2>
    <div className="grid gap-3 sm:grid-cols-2">
      <Field label="Workflow name"><input className={inputClass} name="name" maxLength={200} defaultValue={config?.name} required /></Field>
      <Field label="Qualification threshold"><input className={inputClass} name="threshold" type="number" min={0} max={10000} defaultValue={config?.qualificationThreshold ?? 10} required /></Field>
    </div>
    <fieldset className="space-y-3">
      <legend className="font-semibold">Qualification rules</legend>
      {rules.map(id => {
        const row = config?.qualification[id - 1];
        return <div key={id} className="grid gap-3 rounded-lg border border-slate-200 p-3 sm:grid-cols-2">
          <Field label="Lead field"><select name={"field" + id} defaultValue={row?.field} className={inputClass}>
            {qualificationFields.map(field => <option key={field} value={field}>{field}</option>)}
          </select></Field>
          <Field label="Operator"><select name={"operator" + id} defaultValue={row?.operator} className={inputClass}>
            {qualificationOperators.map(operator => <option key={operator} value={operator}>{operator}</option>)}
          </select></Field>
          <Field label="Match value"><input name={"value" + id} defaultValue={row?.value ?? ""} maxLength={200} className={inputClass} /></Field>
          <Field label="Points"><input name={"points" + id} type="number" min={0} max={200} required defaultValue={row?.points ?? 10} className={inputClass} /></Field>
          <Field label="Rule priority"><input name={"rulePriority" + id} type="number" min={0} max={10000} required defaultValue={row?.priority ?? id} className={inputClass} /></Field>
          <button type="button" className="self-end text-left text-sky-700 underline" onClick={() => setRules(current => current.filter(item => item !== id))}>Remove qualification rule</button>
        </div>;
      })}
      <button type="button" className="text-sky-700 underline disabled:text-slate-500" disabled={rules.length >= 50}
        onClick={() => setRules(current => [...current, Math.max(config?.qualification.length ?? 0, ...current) + 1])}>Add qualification rule</button>
    </fieldset>
    <fieldset className="space-y-3">
      <legend className="font-semibold">Assignment rules</legend>
      {assignments.map(id => {
        const row = config?.assignments[id - 1];
        return <div key={id} className="grid gap-3 rounded-lg border border-slate-200 p-3 sm:grid-cols-2">
          <Field label="Assign to"><select name={"account" + id} defaultValue={row?.accountId ?? ""} required className={inputClass}>
            <option value="" disabled>Select a member</option>{people}
          </select></Field>
          <Field label="Minimum score"><input name={"score" + id} type="number" min={0} max={10000} defaultValue={row?.minimumScore ?? ""} className={inputClass} /></Field>
          <Field label="Service"><input name={"service" + id} maxLength={100} defaultValue={row?.service ?? ""} className={inputClass} /></Field>
          <Field label="Region"><input name={"region" + id} maxLength={100} defaultValue={row?.region ?? ""} className={inputClass} /></Field>
          <Field label="Assignment priority"><input name={"assignPriority" + id} type="number" min={0} max={10000} required defaultValue={row?.priority ?? id} className={inputClass} /></Field>
          <button type="button" className="self-end text-left text-sky-700 underline" onClick={() => setAssignments(current => current.filter(item => item !== id))}>Remove assignment rule</button>
        </div>;
      })}
      <button type="button" className="text-sky-700 underline disabled:text-slate-500" disabled={assignments.length >= 50}
        onClick={() => setAssignments(current => [...current, Math.max(config?.assignments.length ?? 0, ...current) + 1])}>Add assignment rule</button>
    </fieldset>
    <label className="flex items-center gap-2"><input type="checkbox" checked={approval} onChange={event => setApproval(event.target.checked)} /> Require human approval</label>
    {approval && <Field label="Approver"><select name="approver" defaultValue={config?.approvalAccountId ?? ""} className={inputClass}>
      <option value="">Any organization owner or administrator</option>{people}
    </select></Field>}
    <label className="flex items-center gap-2"><input type="checkbox" name="ai" defaultChecked={config?.useAiForAmbiguousLeads} /> Use development AI for ambiguous leads</label>
    {approval && <label className="flex items-center gap-2"><input type="checkbox" name="n8n" defaultChecked={config?.usePrivateOrchestration} /> Continue through private n8n after approval</label>}
    <fieldset className="space-y-3">
      <legend className="font-semibold">Check your rules with a sample inquiry</legend>
      <p className="text-sm text-slate-700">Evaluation previews scoring and assignment. A real test execution uses normal allowance.</p>
      <div className="grid gap-3 sm:grid-cols-2">
        <Field label="Sample source"><select className={inputClass} name="sampleSource"><option value="manual">Manual entry</option>
          <option value="website-form">Website form</option><option value="webhook">Signed webhook</option></select></Field>
        <Field label="Sample email"><input className={inputClass} type="email" name="sampleEmail" maxLength={320} /></Field>
        <Field label="Sample service"><input className={inputClass} name="sampleService" maxLength={100} /></Field>
        <Field label="Sample region"><input className={inputClass} name="sampleRegion" maxLength={100} /></Field>
        <Field label="Sample budget"><input className={inputClass} name="sampleBudget" type="number" min={0} max={1000000000} step="any" /></Field>
        <Field label="Sample inquiry"><input className={inputClass} name="sampleMessage" maxLength={500} /></Field>
      </div>
      <button className="virixa-button-secondary" type="button" disabled={saving || evaluating} onClick={event => void evaluate(event.currentTarget.form)}>Evaluate sample</button>
      {sample && <div role="status" className="rounded-lg bg-sky-50 p-3 text-sm">
        <p>Score {sample.score} · {sample.status}</p>
        <p>{sample.assigneeId ? "Proposed assignment " + (members.find(member => member.accountId === sample.assigneeId)?.email ?? "selected team member") : "No assignment rule matched."}</p>
        <ul>{sample.evaluations.map(rule => <li key={rule.priority}>{rule.field} · {rule.matched ? "+" + rule.points : "No match"}</li>)}</ul>
      </div>}
    </fieldset>
    <div className="flex flex-wrap gap-3">
      <button type="button" className="virixa-button-secondary" disabled={saving || evaluating}
        onClick={event => void saveDraft(event.currentTarget.form)}>Save draft</button>
      <button type="submit" disabled={saving || evaluating} className={buttonClass}>Publish and activate</button>
    </div>
    {status && <p role="status">{status}</p>}
  </form>;
}

function Leads({ root, canManage }: { root: string; canManage: boolean }) {
  const [search, setSearch] = useState("");
  const [filter, setFilter] = useState("");
  const [source, setSource] = useState("");
  const [sort, setSort] = useState("newest");
  const [page, setPage] = useState(1);
  const [revision, setRevision] = useState(0);
  const [selected, setSelected] = useState<string>();
  const [status, setStatus] = useState("");
  const [saving, setSaving] = useState(false);
  const pendingIntake = useRef<{ fingerprint: string; key: string } | null>(null);
  const intakeInProgress = useRef(false);
  const leads = useLeadOpsData<Lead[]>(`${root}/leads?search=${encodeURIComponent(search)}&status=${filter}&sort=${sort}&page=${page}${source ? "&source=" + source : ""}&v=${revision}`);
  const details = useLeadOpsData<LeadDetails>(selected ? `${root}/leads/${selected}?v=${revision}` : null);
  const workflows = useLeadOpsData<Workflow[]>(`${root}/workflows`);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const fields = new FormData(form);
    const workflowId = String(fields.get("workflowId"));
    if (intakeInProgress.current) return;
    const payload = {
      name: String(fields.get("name")), email: String(fields.get("email")) || null,
      company: String(fields.get("company")) || null, message: String(fields.get("message")) || null,
      phone: String(fields.get("phone")) || null, region: String(fields.get("region")) || null,
      service: String(fields.get("service")) || null,
    };
    const fingerprint = JSON.stringify({ workflowId, payload });
    const key = pendingIntake.current?.fingerprint === fingerprint ? pendingIntake.current.key : crypto.randomUUID();
    pendingIntake.current = { fingerprint, key };
    intakeInProgress.current = true;
    setStatus("");
    setSaving(true);
    try {
      const response = await retryLeadAdmission(
        () => authenticatedMutation(root + "/workflows/" + workflowId + "/leads", payload, "POST", { "Idempotency-Key": key }),
        seconds => setStatus("Lead intake is busy. Retrying in " + seconds + " seconds."),
      );
      if (!response.ok) {
        setStatus(response.status === 402 ? "An active paid subscription is required." :
          response.status === 503 ? "The lead was not accepted. Your details are still here. Try again shortly." :
          response.status === 429 ? "Too many leads were submitted. Wait briefly and try again." :
          response.status === 409 ? "The request conflicts with a previous submission or your allowance is exhausted." : "Lead could not be submitted.");
        return;
      }
      const result: { leadId: string; duplicate: boolean } = await response.json();
      setSelected(result.leadId);
      setRevision(value => value + 1);
      pendingIntake.current = null;
      form.reset();
      setStatus(result.duplicate ? "An existing lead matched." : "Lead captured.");
    } catch {
      setStatus("Lead service is unavailable. Retry using the same details.");
    } finally {
      intakeInProgress.current = false;
      setSaving(false);
    }
  }

  return <div className="grid gap-6">
    {(workflows?.data?.length ?? 0) > 0 && <form onSubmit={submit} aria-busy={saving}
      className="grid gap-3 rounded-xl border border-slate-200 bg-white p-5 sm:grid-cols-2">
      <h2 className="text-lg font-semibold sm:col-span-2">Add a lead</h2>
      <fieldset disabled={saving} className="grid min-w-0 gap-3 sm:col-span-2 sm:grid-cols-2">
      <Field label="Workflow"><select className={inputClass} name="workflowId" required>{workflows?.data?.filter(item => item.status === "Active").map(item =>
        <option key={item.id} value={item.id}>{item.name}</option>)}</select></Field>
      <Field label="Name"><input className={inputClass} name="name" maxLength={200} required /></Field>
      <Field label="Email"><input className={inputClass} name="email" type="email" maxLength={320} /></Field>
      <Field label="Phone"><input className={inputClass} name="phone" type="tel" maxLength={50} /></Field>
      <Field label="Company"><input className={inputClass} name="company" maxLength={200} /></Field>
      <Field label="Region"><input className={inputClass} name="region" maxLength={100} /></Field>
      <Field label="Requested service"><input className={inputClass} name="service" maxLength={100} /></Field>
      <Field label="Message"><textarea className={inputClass} name="message" maxLength={4000} /></Field>
      <div><button type="submit" disabled={saving} className={buttonClass}>Capture lead</button></div>
      </fieldset>
      {status && <p role="status">{status}</p>}
    </form>}
    <div className="grid gap-3 sm:grid-cols-2">
      <Field label="Search leads"><input className={inputClass} maxLength={200} value={search}
        onChange={event => { setSearch(event.target.value); setPage(1); }} /></Field>
      <Field label="Lead status"><select className={inputClass} value={filter}
        onChange={event => { setFilter(event.target.value); setPage(1); }}>
        <option value="">All statuses</option><option value="Qualified">Qualified</option>
        <option value="Assigned">Assigned</option><option value="NeedsReview">Needs review</option><option value="AwaitingApproval">Awaiting approval</option>
      </select></Field>
    </div>
    <div className="grid gap-3 sm:grid-cols-2">
      <Field label="Lead source"><select className={inputClass} value={source} onChange={event => { setSource(event.target.value); setPage(1); }}>
        <option value="">All sources</option><option value="manual">Manual entry</option><option value="webhook">Webhook</option>
        <option value="website-form">Website form</option><option value="scheduled">Scheduled</option>
      </select></Field>
      <Field label="Sort leads"><select className={inputClass} value={sort} onChange={event => { setSort(event.target.value); setPage(1); }}>
        <option value="newest">Newest received</option><option value="oldest">Oldest received</option>
        <option value="score">Highest score</option><option value="activity">Latest activity</option>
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
      : <section className="virixa-panel">
        <h2 className="text-lg font-semibold">{details.data.lead.fullName}</h2>
        <dl className="mt-3 grid gap-2 break-words text-sm sm:grid-cols-2">
          <div><dt className="font-medium">Email</dt><dd>{details.data.lead.email ?? "Unavailable"}</dd></div>
          <div><dt className="font-medium">Phone</dt><dd>{details.data.lead.phone ?? "Unavailable"}</dd></div>
          <div><dt className="font-medium">Company</dt><dd>{details.data.lead.companyName ?? "Unavailable"}</dd></div>
          <div><dt className="font-medium">Assigned to</dt><dd>{details.data.assignee ?? "Unassigned"}</dd></div>
          <div><dt className="font-medium">Qualification score</dt><dd>{details.data.lead.qualificationScore ?? "Unscored"}</dd></div>
          <div><dt className="font-medium">Last activity</dt><dd>{new Date(details.data.lead.updatedAt).toLocaleString()}</dd></div>
        </dl>
        {details.data.lead.message && <p className="mt-4 whitespace-pre-wrap break-words">{details.data.lead.message}</p>}
        <h3 className="mt-4 font-semibold">Activity</h3>
        <ul className="space-y-2 break-words text-sm">{details.data.activities.map((activity, index) =>
          <li key={index}>
            {activity.description} <time className="text-slate-600" dateTime={activity.createdAt}>{new Date(activity.createdAt).toLocaleString()}</time>
            {activity.workflowExecutionId && <Link to={"/executions?execution=" + activity.workflowExecutionId}
              className="block text-sky-700 underline">View rules, approval and execution</Link>}
          </li>)}</ul>
        <LeadActions key={selected} root={root} lead={details.data.lead} canManage={canManage} onChanged={() => setRevision(value => value + 1)} />
      </section>)}
  </div>;
}


function LeadActions({ root, lead, canManage, onChanged }: { root: string; lead: LeadDetails["lead"]; canManage: boolean; onChanged: () => void }) {
  const [status, setStatus] = useState("");
  const [saving, setSaving] = useState(false);
  const memberPath = root.replace(/\/leadops$/, "") + "/members";
  const members = useLeadOpsData<WorkflowMember[]>(canManage ? memberPath : null);
  const actor = useLeadOpsData<{ id: string }>("/api/auth/me");

  async function change(event: FormEvent<HTMLFormElement>, action: "notes" | "assignment") {
    event.preventDefault();
    const form = event.currentTarget;
    const data = new FormData(form);
    const value = String(data.get("value") ?? "").trim();
    setSaving(true);
    setStatus("");
    try {
      const response = await authenticatedMutation(root + "/leads/" + lead.id + "/" + action,
        action === "notes" ? { text: value } : { accountId: value || null }, action === "notes" ? "POST" : "PUT");
      if (!response.ok) {
        setStatus(response.status === 409 ? "Resolve the lead’s current decision before reassigning it." : "The lead could not be updated.");
        return;
      }
      if (action === "notes") form.reset();
      setStatus(action === "notes" ? "Note saved." : "Assignment updated.");
      onChanged();
    } catch { setStatus("The lead service is unavailable."); }
    finally { setSaving(false); }
  }

  return <div className="mt-5 space-y-3">
    {(canManage || actor?.data?.id === lead.assignedToUserId) && <form onSubmit={event => change(event, "notes")} className="grid gap-2">
      <Field label="Internal note"><textarea className={inputClass} name="value" maxLength={500} required /></Field>
      <div><button type="submit" className="virixa-button-secondary" disabled={saving}>Save note</button></div>
    </form>}
    {canManage && members?.data && ["Assigned", "Qualified", "NeedsReview"].includes(lead.status) &&
      <form onSubmit={event => change(event, "assignment")} className="grid gap-2">
        <Field label="Assign lead"><select name="value" key={lead.assignedToUserId ?? "unassigned"} defaultValue={lead.assignedToUserId ?? ""} className={inputClass}>
          <option value="">Unassigned</option>
          {members.data.map(member => <option key={member.accountId} value={member.accountId}>{member.email ?? member.accountId}</option>)}
        </select></Field>
        <div><button type="submit" className="virixa-button-secondary" disabled={saving}>Save assignment</button></div>
      </form>}
    {status && <p role="status">{status}</p>}
  </div>;
}

function Executions({ root }: { root: string }) {
  const [params] = useSearchParams();
  const [selected, setSelected] = useState(() => params.get("execution") ?? "");
  const [status, setStatus] = useState("");
  const [trigger, setTrigger] = useState("");
  const [workflow, setWorkflow] = useState("");
  const [days, setDays] = useState("0");
  const workflows = useLeadOpsData<Workflow[]>(root + "/workflows");
  const query = new URLSearchParams({ days });
  if (status) query.set("status", status);
  if (trigger) query.set("source", trigger);
  if (workflow) query.set("workflowId", workflow);
  const result = useLeadOpsData<Execution[]>(root + "/executions?" + query);
  const details = useLeadOpsData<ExecutionDetails>(selected ? `${root}/executions/${selected}` : null);


  return <div className="grid gap-4">
    <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
      <Field label="Workflow"><select value={workflow} className={inputClass} onChange={event => setWorkflow(event.target.value)}>
        <option value="">All workflows</option>{workflows?.data?.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}
      </select></Field>
      <Field label="Execution status"><select value={status} className={inputClass} onChange={event => setStatus(event.target.value)}>
        <option value="">All statuses</option>{["Succeeded", "Failed", "Queued", "RetryScheduled", "AwaitingApproval", "OrchestrationUncertain", "Cancelled"].map(value => <option key={value}>{value}</option>)}
      </select></Field>
      <Field label="Trigger source"><select value={trigger} className={inputClass} onChange={event => setTrigger(event.target.value)}>
        <option value="">All sources</option><option value="manual">Manual entry</option><option value="website-form">Website form</option>
        <option value="webhook">Webhook</option><option value="scheduled">Scheduled</option>
      </select></Field>
      <Field label="Execution period"><select value={days} className={inputClass} onChange={event => setDays(event.target.value)}>
        <option value="0">All time</option><option value="7">Last 7 days</option><option value="30">Last 30 days</option><option value="90">Last 90 days</option>
      </select></Field>
    </div>
    {result?.error ? <p role="alert">Executions could not be loaded.</p> : !result?.data ? <p role="status">Loading executions…</p> :
      result.data.length === 0 ? <p>No executions match these filters.</p> :
        <ul className="divide-y rounded-xl border border-slate-200 bg-white px-5">{result.data.map(execution =>
      <li key={execution.id} className="flex flex-wrap justify-between gap-3 py-3">
        <button onClick={() => setSelected(execution.id)} className="break-all text-left font-semibold text-sky-700 hover:underline">{execution.workflowName ?? execution.id}</button>
        <span>{execution.createdAt && new Date(execution.createdAt).toLocaleString() + " · "}{execution.triggerType} · {execution.status}</span>
      </li>)}</ul>}
    {selected && (details?.error ? <p role="alert">Execution details could not be loaded.</p> : !details?.data ? <p role="status">Loading execution details…</p>
      : <section className="space-y-3 rounded-xl border border-slate-200 bg-white p-5">
        <h2 className="text-lg font-semibold">Execution details</h2>
        <p className="break-all text-sm">Version {details.data.execution.workflowVersionId}</p>
        <p className="break-all text-sm">Correlation {details.data.execution.correlationId}</p>
        <p>{details.data.execution.triggerType} · {details.data.execution.status}</p>
        {details.data.execution.createdAt && <p>Submitted {new Date(details.data.execution.createdAt).toLocaleString()}</p>}
        {details.data.execution.startedAt && <p>Started {new Date(details.data.execution.startedAt).toLocaleString()}</p>}
        {details.data.execution.completedAt && <p>Finished {new Date(details.data.execution.completedAt).toLocaleString()}</p>}
        {details.data.execution.createdAt && details.data.execution.startedAt &&
          <p>Queue wait {Math.max(0, Math.round((Date.parse(details.data.execution.startedAt) - Date.parse(details.data.execution.createdAt)) / 1000))} seconds</p>}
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
          {details.data.decisions.aiDecision && <p>AI decision: {details.data.decisions.aiDecision.Reason}
            {details.data.decisions.aiDecision.Analysis && <span> · {details.data.decisions.aiDecision.Analysis.Summary} (simulated)</span>}
            {details.data.decisions.aiDecision.Analysis?.RequestedService && <span> · Requested service {details.data.decisions.aiDecision.Analysis.RequestedService}</span>}</p>}
          <p>{details.data.decisions.assignmentPriority === null ? "No assignment rule matched." : `Assignment rule priority ${details.data.decisions.assignmentPriority} matched.`}</p>
          <ul className="text-sm">{details.data.decisions.evaluations.map(rule =>
            <li key={rule.Priority}>{rule.Field} · {rule.Operator} · {rule.Matched ? "Matched" : "No match"}</li>)}</ul>
        </>}
      </section>)}
  </div>;
}


function Approvals({ root }: { root: string }) {
  type Approval = { id: string; workflowExecutionId: string; status: string; assignedToUserId: string | null; expiresAt: string; decisionReason: string | null; requestedAt: string; lead?: { id: string; fullName: string }; execution?: { status: string; workflowName: string } };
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
      {item.lead && <p className="font-medium">{item.lead.fullName}</p>}
      {item.execution && <p>{item.execution.workflowName} · Workflow execution {item.execution.status}</p>}
      <p className="text-sm">Requested {new Date(item.requestedAt).toLocaleString()}</p>
      <p className="text-sm text-slate-700">Review whether the workflow should finalize and assign this inquiry.</p>
      <Link to={"/executions?execution=" + item.workflowExecutionId} className="text-sm text-sky-700 underline">Review execution details</Link>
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

type Overview = {
  leads: number; workflows: number; pendingApprovals: number;
  leadTotals: { status: string; count: number }[]; executions: { status: string; count: number }[];
  recentLeads: { id: string; fullName: string; status: string }[];
  recentExecutions: { id: string; status: string; triggerType: string; createdAt: string }[];
};
type IntegrationStatus = {
  webhook: boolean; websiteForm: boolean; privateDispatch: boolean; simulatedAi: boolean;
  configuredSources: { name: string; source: string; path: string }[];
  sourceActivity: { source: string; lastSuccess: string | null; lastFailure: string | null }[];
};
type Schedule = {
  id: string; name: string; workflowId: string; isActive: boolean; zone: string; localTime: string;
  missedPolicy: string; overlapPolicy: string; nextRunAt: string | null; startDate: string | null;
  lead: { name: string; email: string | null; phone: string | null } | null;
};
type ScheduleHistory = { occurrences: { occurrence: string; outcome: string; executionId: string | null }[]; executions: Execution[] };


function Overview({ root }: { root: string }) {
  const [days, setDays] = useState("0");
  const data = useLeadOpsData<Overview>(root + "/overview?days=" + days);
  const summary = data?.data;
  const tally = (states: string[]) => summary?.leadTotals.filter(item => states.includes(item.status)).reduce((sum, item) => sum + item.count, 0) ?? 0;
  return <div className="space-y-6">
    <div className="flex flex-wrap items-end justify-between gap-3">
      <h2 className="text-lg font-semibold">LeadOps activity</h2>
      <Field label="Activity period"><select value={days} className={inputClass} onChange={event => setDays(event.target.value)}>
        <option value="0">All time</option><option value="7">Last 7 days</option><option value="30">Last 30 days</option><option value="90">Last 90 days</option>
      </select></Field>
    </div>
    {data?.error ? <p role="alert">Overview could not be loaded.</p> : !summary ? <p role="status">Loading organization overview…</p> : <>
      <dl className="grid grid-cols-2 gap-3 lg:grid-cols-3">
        {([["Leads", summary.leads], ["Qualified or assigned", tally(["Qualified", "Assigned"])], ["Assigned", tally(["Assigned"])],
          ["Needs attention", tally(["NeedsReview", "AwaitingApproval"])], ["Active workflows", summary.workflows], ["Pending approvals", summary.pendingApprovals]] as const).map(([label, value]) =>
          <div key={label} className="virixa-panel"><dt>{label}</dt><dd className="mt-1 text-2xl font-semibold text-sky-700">{value.toLocaleString()}</dd></div>)}
      </dl>
      <nav aria-label="Workspace quick actions" className="flex flex-wrap gap-4 text-sm font-semibold text-sky-700">
        <Link to="/leads">Add a lead</Link><Link to="/workflows">Configure workflows</Link><Link to="/approvals">Review approvals</Link>
        <Link to="/schedules">View schedules</Link><Link to="/integrations">Check integrations</Link><Link to="/usage">View allowance</Link>
      </nav>
      <div className="grid gap-4 lg:grid-cols-2">
        <section className="virixa-panel"><h2 className="font-semibold">Recent leads</h2>
          {summary.recentLeads.length === 0 ? <p className="mt-3">No leads in this period.</p> :
            <ul className="mt-2 divide-y divide-slate-200">{summary.recentLeads.map(lead =>
              <li key={lead.id} className="flex flex-wrap justify-between gap-2 py-2"><span>{lead.fullName}</span><span>{lead.status}</span></li>)}</ul>}
        </section>
        <section className="virixa-panel"><h2 className="font-semibold">Recent workflow activity</h2>
          {summary.recentExecutions.length === 0 ? <p className="mt-3">No executions in this period.</p> :
            <ul className="mt-2 divide-y divide-slate-200">{summary.recentExecutions.map(item =>
              <li key={item.id} className="flex flex-wrap justify-between gap-2 py-2"><span>{new Date(item.createdAt).toLocaleString()} · {item.triggerType}</span><span>{item.status}</span></li>)}</ul>}
        </section>
      </div>
      {summary.executions.length > 0 && <section><h2 className="font-semibold">Execution outcomes</h2>
        <dl className="mt-2 divide-y rounded-xl border border-slate-200 bg-white px-4">{summary.executions.map(item =>
          <div key={item.status} className="flex justify-between gap-4 py-2"><dt>{item.status}</dt><dd>{item.count.toLocaleString()}</dd></div>)}</dl></section>}
    </>}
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
  return <div className="space-y-5">
    <dl className="divide-y rounded-xl border border-slate-200 bg-white px-4">{rows.map(([name, status]) =>
      <div key={name} className="flex flex-wrap justify-between gap-2 py-3"><dt className="font-medium">{name}</dt><dd>{status}</dd></div>)}</dl>
    {result.data.configuredSources.length > 0 && <section className="virixa-panel">
      <h2 className="font-semibold">Signed intake setup</h2>
      <p className="my-3 text-sm text-slate-700">Submit JSON from your server. Keep signing keys in that server’s secret store. Use the same event ID and body for retries and sign again with a fresh timestamp.</p>
      <dl className="space-y-4">{result.data.configuredSources.map(item => {
        const activity = result.data?.sourceActivity.find(row => row.source === item.source);
        return <div key={item.path}>
          <dt className="font-medium">{item.name} · {item.source}</dt>
          <dd><code className="break-all text-sm">{(process.env.NEXT_PUBLIC_API_URL ?? "").replace(/\/$/, "") + item.path}</code></dd>
          <dd className="text-sm text-slate-700">
            {activity?.lastSuccess ? "Last completed " + new Date(activity.lastSuccess).toLocaleString() : "No completed intake from this source yet."}
            {activity?.lastFailure && " · Last failed " + new Date(activity.lastFailure).toLocaleString()}
          </dd>
        </div>;
      })}</dl>
      <details className="mt-4"><summary className="cursor-pointer font-medium">Request format and retry guidance</summary>
        <p className="mt-2 text-sm">POST application/json with name and email or phone. Include X-Virixa-Event, X-Virixa-Timestamp and X-Virixa-Signature. Sign the organization ID, workflow ID, source, timestamp, event ID and SHA-256 body digest with the source’s HMAC-SHA256 key. Follow Retry-After on a 503 response.</p>
        <pre className="mt-2 overflow-x-auto rounded-lg bg-slate-50 p-2 text-sm">{'{"name":"Sample inquiry","email":"lead@example.test"}'}</pre>
      </details>
    </section>}
  </div>;
}

function Schedules({ root, canManage }: { root: string; canManage: boolean }) {
  const [revision, setRevision] = useState(0);
  const [editing, setEditing] = useState<string>();
  const [params] = useSearchParams();
  const [selected, setSelected] = useState(() => params.get("execution") ?? "");
  const [message, setMessage] = useState("");
  const [saving, setSaving] = useState(false);
  const result = useLeadOpsData<Schedule[]>(root + "/schedules?v=" + revision);
  const workflows = useLeadOpsData<Workflow[]>(canManage ? root + "/workflows" : null);
  const history = useLeadOpsData<ScheduleHistory>(selected ? root + "/schedules/" + selected + "/history?v=" + revision : null);
  const schedule = result?.data?.find(item => item.id === editing);

  async function toggle(item: Schedule) {
    setSaving(true);
    try {
      const response = await authenticatedMutation(root + "/schedules/" + item.id + "/activation", { active: !item.isActive }, "PUT");
      if (!response.ok) { setMessage("Schedule status could not be changed. Check the subscription and workflow status."); return; }
      setRevision(current => current + 1);
      setMessage(item.isActive ? "Schedule paused." : "Schedule resumed.");
    } catch { setMessage("Schedule service is unavailable."); }
    finally { setSaving(false); }
  }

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
        missedPolicy: value("missed"), overlapPolicy: value("overlap"), active: fields.has("active"), startDate: value("start") || null,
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
          {canManage && <button type="button" disabled={saving} className="text-sky-700 underline" onClick={() => void toggle(item)}>
            {item.isActive ? "Pause" : "Resume"}</button>}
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
      <p className="text-sm text-slate-700 sm:col-span-2">Runs use the selected time zone. A new admitted inquiry uses workflow allowance. Clear Active to pause the schedule.</p>
      <Field label="Schedule name"><input name="name" required maxLength={160} defaultValue={schedule?.name} className={inputClass} /></Field>
      <Field label="Workflow"><select name="workflow" required defaultValue={schedule?.workflowId ?? ""} className={inputClass}>
        <option value="" disabled>Select a workflow</option>
        {workflows?.data?.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}
      </select></Field>
      <Field label="Start date (optional)"><input type="date" name="start" defaultValue={schedule?.startDate ?? ""} className={inputClass} /></Field>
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

type SetupProgress = { objective: string; source: string; workflowId: string | null; executionId: string | null; completed: boolean };
type SetupData = { progress: SetupProgress | null; workflows: Workflow[]; runs: { id: string; workflowId: string; completedAt: string }[]; hasPaidEntitlement: boolean };
const objectives = [["RespondFaster", "Respond to inquiries faster"], ["Qualify", "Qualify incoming leads"], ["Assign", "Assign leads to the right person"], ["Track", "Improve lead tracking"], ["Approve", "Review important actions"]];

function Onboarding({ root, canManage }: { root: string; canManage: boolean }) {
  const [revision, setRevision] = useState(0);
  const result = useLeadOpsData<SetupData>(canManage ? root + "/onboarding?v=" + revision : null);
  if (!canManage) return <p>An organization owner or administrator can manage setup.</p>;
  if (result?.error) return <p role="alert">Organization setup could not be loaded.</p>;
  if (!result?.data) return <p role="status">Loading organization setup…</p>;
  return <OnboardingForm root={root} data={result.data} onSaved={() => setRevision(current => current + 1)} />;
}

function OnboardingForm({ root, data, onSaved }: { root: string; data: SetupData; onSaved: () => void }) {
  const [workflow, setWorkflow] = useState(data.progress?.workflowId ?? "");
  const [status, setStatus] = useState("");
  const [saving, setSaving] = useState(false);
  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const fields = new FormData(form);
    const finish = (event.nativeEvent as SubmitEvent).submitter?.getAttribute("value") === "finish";
    setSaving(true);
    setStatus("");
    try {
      const response = await authenticatedMutation(root + "/onboarding", {
        objective: fields.get("objective"), source: fields.get("source"), workflowId: workflow || null,
        executionId: fields.get("execution") || null, completed: finish,
      }, "PUT");
      if (!response.ok) {
        setStatus(response.status === 402 ? "An active subscription is required to complete testing." :
          response.status === 409 ? "Run the selected workflow successfully from your chosen lead source first." : "Progress could not be saved.");
        return;
      }
      onSaved();
    } catch { setStatus("The setup service is unavailable. Your selections are still here."); }
    finally { setSaving(false); }
  }
  return <form onSubmit={save} className="virixa-panel grid gap-5">
    {data.progress && <p role="status">{data.progress.completed ? "Setup complete." : "Saved setup progress."}</p>}
    <section className="grid gap-3 sm:grid-cols-2">
      <h2 className="font-semibold sm:col-span-2">Choose an objective and lead source</h2>
      <Field label="Business objective"><select name="objective" className={inputClass} defaultValue={data.progress?.objective ?? "Qualify"}>
        {objectives.map(([value, label]) => <option key={value} value={value}>{label}</option>)}
      </select></Field>
      <Field label="Lead source"><select name="source" className={inputClass} defaultValue={data.progress?.source ?? "manual"}>
        <option value="manual">Manual entry</option><option value="website-form">Website form</option><option value="webhook">Signed webhook</option>
      </select></Field>
      <Link className="text-sky-700 underline sm:col-span-2" to="/integrations">Check connection requirements</Link>
    </section>
    <section className="grid gap-3">
      <h2 className="font-semibold">Configure and publish your workflow</h2>
      <p>Set qualification criteria, assignment rules and any required approvals.</p>
      <Link className="text-sky-700 underline" to="/workflows">Configure workflows</Link>
      <Field label="Published workflow"><select className={inputClass} value={workflow} onChange={event => setWorkflow(event.target.value)}>
        <option value="">Choose a workflow after publishing</option>{data.workflows.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}
      </select></Field>
    </section>
    <section className="grid gap-3">
      <h2 className="font-semibold">Test an inquiry and review the result</h2>
      <p>{data.hasPaidEntitlement ? "Use a synthetic inquiry. A new admitted test uses the normal workflow allowance." : "An active subscription is required for workflow publication and test execution."}</p>
      <div className="flex flex-wrap gap-4"><Link className="text-sky-700 underline" to="/leads">Open lead intake</Link><Link className="text-sky-700 underline" to="/executions">Review execution history</Link></div>
      <Field label="Successful test execution"><select key={workflow} name="execution" className={inputClass} defaultValue={data.progress?.executionId ?? ""}>
        <option value="">Choose an execution</option>
        {data.runs.filter(run => run.workflowId === workflow).map(run => <option key={run.id} value={run.id}>{new Date(run.completedAt).toLocaleString()} · {run.id.slice(0, 8)}</option>)}
      </select></Field>
    </section>
    <div className="flex flex-wrap gap-3">
      <button type="submit" disabled={saving} className="virixa-button-secondary">Save progress</button>
      <button type="submit" value="finish" disabled={saving || !workflow || !data.hasPaidEntitlement} className={buttonClass}>Finish setup</button>
    </div>
    {status && <p role="status">{status}</p>}
  </form>;
}


type Inbox = { unread: number; recent: { id: string; type: string; message: string; createdAt: string; isRead: boolean }[] };

function Notifications({ root }: { root: string }) {
  const [revision, setRevision] = useState(0);
  const [status, setStatus] = useState("");
  const path = root.replace(/\/leadops$/, "") + "/notifications";
  const result = useLeadOpsData<Inbox>(path + "?v=" + revision);
  async function markRead(id: string) {
    try {
      if (!(await authenticatedMutation(path + "/" + id + "/read", undefined, "PUT")).ok) {
        setStatus("Notification could not be updated."); return;
      }
      setStatus("Notification marked as read.");
      setRevision(current => current + 1);
    } catch { setStatus("The notification service is unavailable."); }
  }
  if (result?.error) return <p role="alert">Notifications could not be loaded.</p>;
  if (!result?.data) return <p role="status">Loading notifications…</p>;
  return <div className="virixa-panel">
    <h2 className="font-semibold">{result.data.unread} unread</h2>
    {status && <p role="status">{status}</p>}
    {result.data.recent.length === 0 ? <p className="mt-2">You have no notifications.</p> :
      <ul className="mt-3 divide-y divide-slate-200">{result.data.recent.map(item =>
        <li className="space-y-1 py-3" key={item.id}>
          <p className={item.isRead ? "" : "font-semibold"}>{item.message}</p>
          <p className="text-sm text-slate-700"><time dateTime={item.createdAt}>{new Date(item.createdAt).toLocaleString()}</time> · {item.isRead ? "Read" : "Unread"}</p>
          <div className="flex flex-wrap gap-3 text-sm text-sky-700">
            <Link className="underline" to={item.type === "ApprovalRequested" ? "/approvals" : "/leads"}>Open workspace</Link>
            {!item.isRead && <button type="button" className="underline" onClick={() => void markRead(item.id)}>Mark as read</button>}
          </div>
        </li>)}</ul>}
  </div>;
}
