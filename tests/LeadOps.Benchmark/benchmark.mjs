import { retryLeadAdmission } from "../../frontend/lib/lead-admission.ts";
import { randomUUID } from "node:crypto";
import { setTimeout as sleep } from "node:timers/promises";

const input = [];
for await (const chunk of process.stdin) input.push(chunk);
const { api, credentials } = JSON.parse(Buffer.concat(input).toString("utf8"));
const run = randomUUID().replaceAll("-", "").slice(0, 12);

async function login({ email, password }, index) {
  const cookies = new Map();
  async function request(path, method = "GET", body, headers = {}) {
    const response = await fetch(api + path, {
      method,
      headers: {
        ...headers,
        Cookie: Array.from(cookies, ([key, value]) => key + "=" + value).join("; "),
        ...(body ? { "Content-Type": "application/json" } : {}),
      },
      body: body ? JSON.stringify(body) : undefined,
      signal: AbortSignal.timeout(45000),
    });
    for (const cookie of response.headers.getSetCookie()) {
      const pair = cookie.split(";")[0];
      const separator = pair.indexOf("=");
      cookies.set(pair.slice(0, separator), pair.slice(separator + 1));
    }
    return response;
  }
  async function get(path) {
    const response = await request(path);
    if (!response.ok) throw new Error("Unexpected HTTP " + response.status + " for " + path);
    return response.json();
  }
  const firstToken = (await get("/api/auth/csrf")).token;
  const session = await request("/api/auth/login", "POST", { email, password }, { "X-CSRF-Token": firstToken });
  if (session.status !== 204) throw new Error("Benchmark account could not sign in");
  const account = await get("/api/auth/me");
  const org = (await get("/api/organizations")).find(item => item.name === "UAT benchmark " + (11 + index));
  if (!org) throw new Error("Benchmark tenant is missing");
  const root = "/api/organizations/" + org.id;
  const workflow = (await get(root + "/leadops/workflows")).find(item => item.name === "Synthetic benchmark");
  if (!workflow) throw new Error("Benchmark workflow is missing");
  const token = (await get("/api/auth/csrf")).token;
  return {
    root, account, get, request,
    async submit(body, key, retry = false) {
      const send = () => request(root + "/leadops/workflows/" + workflow.id + "/leads", "POST", body, {
        "X-CSRF-Token": token, "Idempotency-Key": key, Prefer: "respond-async",
      });
      const response = retry ? await retryLeadAdmission(send, () => {}) : await send();
      return { status: response.status, details: response.ok ? await response.json() : null };
    },
  };
}

const tenants = await Promise.all(credentials.map(login));
for (const [index, tenant] of tenants.entries()) {
  const denied = await tenant.request(tenants[1 - index].root + "/leadops/leads");
  if (denied.status !== 404) throw new Error("Cross-tenant benchmark access was accepted");
}

const mean = values => values.length ? values.reduce((sum, next) => sum + next, 0) / values.length : 0;
const stages = [];
for (const size of [10, 50, 100]) {
  const before = await Promise.all(tenants.map(tenant => tenant.get(tenant.root + "/usage")));
  let peakQueueDepth = 0;
  let active = true;
  const monitor = (async () => {
    while (active) {
      const snapshots = await Promise.all(tenants.map(tenant => tenant.get(tenant.root + "/leadops/overview")));
      const queued = snapshots.flatMap(snapshot => snapshot.executions).filter(item => ["Queued", "RetryScheduled"].includes(item.status));
      peakQueueDepth = Math.max(peakQueueDepth, queued.reduce((sum, item) => sum + item.count, 0));
      await sleep(200);
    }
  })();
  const prefix = run + "-" + size;
  const started = performance.now();
  const admissions = await Promise.all(Array.from({ length: size }, async (_, index) => {
    const tenantIndex = index % tenants.length;
    const key = prefix + "-" + index;
    const body = { name: "Synthetic benchmark inquiry " + key, email: key + "@benchmark.example.test", message: "Request for a product demonstration." };
    const attempt = await tenants[tenantIndex].submit(body, key);
    return { ...attempt, tenantIndex, key, body };
  }));
  const acceptanceMs = performance.now() - started;
  const capacityRejections = admissions.filter(item => item.status === 503);
  const recovered = new Map();
  for (let index = 0; index < capacityRejections.length; index += 8) {
    await Promise.all(capacityRejections.slice(index, index + 8).map(async item => {
      const response = await tenants[item.tenantIndex].submit(item.body, item.key, true);
      recovered.set(item.key, { ...item, ...response });
    }));
  }
  const finalAdmissions = admissions.map(item => recovered.get(item.key) ?? item);
  const accepted = finalAdmissions.filter(item => (item.status === 202 || item.status === 200) && item.details?.executionId);
  const rejected = finalAdmissions.filter(item => !accepted.includes(item));
  const results = new Map();
  const pending = new Map(accepted.map(item => [item.details.executionId, item]));
  const waitStages = ["Queued", "Running", "RetryScheduled"];
  while (pending.size && performance.now() - started < 180000) {
    const ids = [...pending].slice(0, 20);
    await Promise.all(ids.map(async ([id, item]) => {
      const tenant = tenants[item.tenantIndex];
      const details = await tenant.get(tenant.root + "/leadops/executions/" + id);
      if (!waitStages.includes(details.execution.status)) {
        pending.delete(id);
        results.set(id, details);
      }
    }));
    if (pending.size) await sleep(250);
  }
  active = false;
  await monitor;
  const elapsedMs = performance.now() - started;
  if (pending.size) throw new Error("Some benchmark executions did not settle");
  const replay = await Promise.all(tenants.map(async (tenant, index) => {
    const sample = accepted.find(item => item.tenantIndex === index);
    if (!sample) return 0;
    const repeat = await tenant.submit(sample.body, sample.key);
    return Number(repeat.status === 200 && repeat.details.duplicate && repeat.details.executionId === sample.details.executionId);
  }));
  const after = await Promise.all(tenants.map(tenant => tenant.get(tenant.root + "/usage")));
  const leads = await Promise.all(tenants.map(tenant => tenant.get(tenant.root + "/leadops/leads?size=100&search=" + prefix)));
  const states = [...results.values()];
  const succeeded = states.filter(result => result.execution.status === "Succeeded");
  const workflowCharges = after.reduce((sum, usage, index) => sum + usage.workflowsConsumed - before[index].workflowsConsumed, 0);
  const row = {
    concurrent: size, accepted: accepted.length, rejected: rejected.length,
    initiallyRejected: admissions.filter(item => item.status !== 202).length, retried: capacityRejections.length,
    recovered: accepted.filter(item => recovered.has(item.key)).length,
    rejectionCodes: [...new Set(rejected.map(item => item.status))],
    uniqueLeads: leads.flat().length, succeeded: succeeded.length, failed: states.length - succeeded.length,
    duplicateSubmissionsPrevented: replay.reduce((sum, value) => sum + value, 0),
    duplicateExecutions: accepted.length - new Set(accepted.map(item => item.details.executionId)).size,
    duplicateCharges: Math.max(0, workflowCharges - leads.flat().length), workflowCharges,
    processedWithoutAi: states.filter(item => item.usage?.aiCredits === 0).length,
    requiredAi: states.filter(item => item.decisions?.aiRequired).length,
    simulatedUsd: states.reduce((sum, item) => sum + (item.usage?.costUsd ?? 0), 0),
    reviewRequired: leads.flat().filter(lead => ["NeedsReview", "AwaitingApproval"].includes(lead.status)).length,
    approvalOutcomes: states.flatMap(result => result.approvals).map(approval => approval.status),
    assignmentCorrect: leads.reduce((sum, items, index) => sum + items.filter(item => item.assignedToUserId === tenants[index].account.id).length, 0),
    completedByTenant: tenants.map((_, index) => accepted.filter(item => item.tenantIndex === index && results.get(item.details.executionId)?.execution.status === "Succeeded").length),
    peakQueueDepth, meanQueueWaitMs: Math.round(mean(succeeded.map(({ execution }) => Date.parse(execution.startedAt) - Date.parse(execution.createdAt)))),
    meanExecutionMs: Math.round(mean(succeeded.map(({ execution }) => Date.parse(execution.completedAt) - Date.parse(execution.startedAt)))),
    throughputPerSecond: Number((succeeded.length * 1000 / elapsedMs).toFixed(2)),
    meanAdmissionBatchMs: Math.round(acceptanceMs), wallMs: Math.round(elapsedMs),
  };
  stages.push(row);
  console.log(JSON.stringify(row));
  if (admissions.some(item => item.status === 500) || row.rejectionCodes.some(code => code === 500) || row.duplicateExecutions || row.duplicateCharges || row.failed || row.assignmentCorrect !== row.uniqueLeads)
    throw new Error("Benchmark correctness assertions failed");
}
console.log("Benchmarked " + stages.reduce((sum, stage) => sum + stage.uniqueLeads, 0) + " unique leads across two isolated tenants.");

