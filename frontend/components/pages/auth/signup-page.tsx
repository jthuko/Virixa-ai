import { useMemo, useState } from "react";
import { Link, Navigate, useNavigate, useSearchParams } from "react-router-dom";
import { PageShell } from "../../ui/page-shell";
import { getPlanByKey } from "../../data/pricing";
import {
  getDevPlanOptions,
  getStoredDevUser,
  isDevModeEnabled,
  setSelectedPlanKey,
  signUpDevUser,
} from "../../../lib/dev-auth";

export function SignUpPage() {
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const selectedPlan = getPlanByKey(searchParams.get("plan"));
  const [form, setForm] = useState({ name: "", email: "", password: "", confirmPassword: "" });
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [selectedDevPlan, setSelectedDevPlan] = useState<string>(searchParams.get("plan") ?? "starter");
  const selectedPlanDetails = getPlanByKey(selectedDevPlan);

  const devModeEnabled = isDevModeEnabled();
  const devPlanOptions = useMemo(() => getDevPlanOptions(), []);
  const storedUser = getStoredDevUser();

  if (storedUser) {
    return <Navigate to="/dashboard" replace />;
  }

  const handleSubmit = (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setError(null);
    setSuccess(null);

    if (!devModeEnabled) {
      setError("Developer mode is disabled. Set VITE_DEV_MODE=true locally to use test access.");
      return;
    }

    if (form.password !== form.confirmPassword) {
      setError("Passwords do not match.");
      return;
    }

    const result = signUpDevUser({
      name: form.name,
      email: form.email,
      password: form.password,
      planKey: (selectedDevPlan as "starter" | "growth" | "scale") || "starter",
    });

    if (!result.ok) {
      setError(result.message);
      return;
    }

    setSelectedPlanKey(result.user.planKey);
    setSuccess("Developer test account created. Redirecting to dashboard...");
    window.setTimeout(() => navigate("/dashboard"), 400);
  };

  return (
    <PageShell>
      <div className="mx-auto flex min-h-screen max-w-6xl items-center justify-center px-6 py-16 lg:px-8">
        <div className="grid w-full gap-8 rounded-[2rem] border border-slate-200 bg-white p-8 shadow-sm lg:grid-cols-[0.9fr_1.1fr] lg:p-10">
          <div className="space-y-4">
            <p className="text-sm font-semibold uppercase tracking-[0.35em] text-sky-600">Create account</p>
            <h1 className="text-3xl font-semibold tracking-tight text-slate-950">Choose a Plan</h1>
            <p className="text-lg leading-8 text-slate-600">A subscription is required before AI video generation begins. Select your plan to continue.</p>
            <div className="rounded-2xl border border-slate-200 bg-slate-50 p-4">
              <p className="text-sm font-semibold text-slate-900">Selected plan</p>
              <p className="mt-1 text-sm text-slate-600">{selectedPlanDetails.name} — {selectedPlanDetails.price}</p>
              <p className="mt-1 text-sm text-slate-600">{selectedPlanDetails.credits} • {selectedPlanDetails.socialAccounts}</p>
            </div>
          </div>

          <form className="space-y-4 rounded-3xl border border-slate-200 bg-slate-50 p-6" onSubmit={handleSubmit}>
            <div>
              <label className="mb-2 block text-sm font-medium text-slate-700">Full Name</label>
              <input value={form.name} onChange={(event) => setForm((current) => ({ ...current, name: event.target.value }))} className="w-full rounded-2xl border border-slate-300 px-3 py-2.5 text-sm outline-none focus:border-sky-500" placeholder="Jordan Lee" />
            </div>
            <div>
              <label className="mb-2 block text-sm font-medium text-slate-700">Email</label>
              <input type="email" value={form.email} onChange={(event) => setForm((current) => ({ ...current, email: event.target.value }))} className="w-full rounded-2xl border border-slate-300 px-3 py-2.5 text-sm outline-none focus:border-sky-500" placeholder="you@company.com" />
            </div>
            <div>
              <label className="mb-2 block text-sm font-medium text-slate-700">Password</label>
              <input type="password" value={form.password} onChange={(event) => setForm((current) => ({ ...current, password: event.target.value }))} className="w-full rounded-2xl border border-slate-300 px-3 py-2.5 text-sm outline-none focus:border-sky-500" placeholder="••••••••" />
            </div>
            <div>
              <label className="mb-2 block text-sm font-medium text-slate-700">Confirm Password</label>
              <input type="password" value={form.confirmPassword} onChange={(event) => setForm((current) => ({ ...current, confirmPassword: event.target.value }))} className="w-full rounded-2xl border border-slate-300 px-3 py-2.5 text-sm outline-none focus:border-sky-500" placeholder="••••••••" />
            </div>

            {devModeEnabled ? (
              <div className="rounded-2xl border border-amber-200 bg-amber-50 p-3 text-sm text-amber-800">
                <p className="font-semibold">Developer Test Access</p>
                <p className="mt-1">This local-only flow creates an active test subscription without payment. It is for internal testing only.</p>
                <div className="mt-3 space-y-2">
                  {devPlanOptions.map((plan) => (
                    <label key={plan.key} className="flex cursor-pointer items-center gap-2 rounded-xl border border-amber-200 bg-white px-3 py-2">
                      <input
                        type="radio"
                        name="dev-plan"
                        value={plan.key}
                        checked={selectedDevPlan === plan.key}
                        onChange={(event) => {
                          const nextPlan = event.target.value;
                          setSelectedDevPlan(nextPlan);
                          setSelectedPlanKey(nextPlan as "starter" | "growth" | "scale");
                        }}
                      />
                      <span className="text-sm font-medium text-slate-800">{plan.label} — {plan.price}</span>
                    </label>
                  ))}
                </div>
              </div>
            ) : null}

            {error ? <p className="rounded-2xl border border-rose-200 bg-rose-50 px-3 py-2 text-sm text-rose-700">{error}</p> : null}
            {success ? <p className="rounded-2xl border border-emerald-200 bg-emerald-50 px-3 py-2 text-sm text-emerald-700">{success}</p> : null}

            <button type="submit" className="block w-full rounded-full bg-sky-600 px-4 py-3 text-center text-sm font-semibold text-white transition hover:bg-sky-700">
              Create Developer Test Account
            </button>
            <div className="text-center text-sm text-slate-600">
              Already have an account?{' '}
              <Link to="/login" className="font-semibold text-sky-700">Log in instead</Link>
            </div>
          </form>
        </div>
      </div>
    </PageShell>
  );
}
