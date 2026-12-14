import assert from "node:assert/strict";
import { retryLeadAdmission } from "../../frontend/lib/lead-admission.ts";

const delays = [];
const notices = [];
const responses = [503, 503, 202];
const recovered = await retryLeadAdmission(
  async () => new Response(null, { status: responses.shift(), headers: { "Retry-After": "3" } }),
  seconds => notices.push(seconds), async delay => { delays.push(delay); }, () => 0.5,
);
assert.equal(recovered.status, 202);
assert.deepEqual(delays, [3200, 3200]);
assert.deepEqual(notices, [4, 4]);
let count = 0;
const exhausted = await retryLeadAdmission(
  async () => { count++; return new Response(null, { status: 503 }); },
  () => {}, async () => {}, () => 0,
);
assert.equal(exhausted.status, 503);
assert.equal(count, 3);
const deferred = await retryLeadAdmission(
  async () => new Response(null, { status: 503, headers: { "Retry-After": "120" } }),
  () => assert.fail(), async () => assert.fail(),
);
assert.equal(deferred.status, 503);
const denied = await retryLeadAdmission(async () => new Response(null, { status: 402 }), () => assert.fail());
assert.equal(denied.status, 402);
console.log("7 lead admission retry assertions passed.");

