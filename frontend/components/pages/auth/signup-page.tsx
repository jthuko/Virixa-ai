import { Link, useSearchParams } from "react-router-dom";
import { PageShell } from "../../ui/page-shell";
import { getPlanByKey } from "../../data/pricing";

export function SignUpPage() {
  const [searchParams] = useSearchParams();
  const selectedPlan = getPlanByKey(searchParams.get("plan"));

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
              <p className="mt-1 text-sm text-slate-600">{selectedPlan.name} — {selectedPlan.price}</p>
              <p className="mt-1 text-sm text-slate-600">{selectedPlan.credits} • {selectedPlan.socialAccounts}</p>
            </div>
          </div>

          <form className="space-y-4 rounded-3xl border border-slate-200 bg-slate-50 p-6">
            <div>
              <label className="mb-2 block text-sm font-medium text-slate-700">Full Name</label>
              <input className="w-full rounded-2xl border border-slate-300 px-3 py-2.5 text-sm outline-none focus:border-sky-500" placeholder="Jordan Lee" />
            </div>
            <div>
              <label className="mb-2 block text-sm font-medium text-slate-700">Email</label>
              <input type="email" className="w-full rounded-2xl border border-slate-300 px-3 py-2.5 text-sm outline-none focus:border-sky-500" placeholder="you@company.com" />
            </div>
            <div>
              <label className="mb-2 block text-sm font-medium text-slate-700">Password</label>
              <input type="password" className="w-full rounded-2xl border border-slate-300 px-3 py-2.5 text-sm outline-none focus:border-sky-500" placeholder="••••••••" />
            </div>
            <div>
              <label className="mb-2 block text-sm font-medium text-slate-700">Confirm Password</label>
              <input type="password" className="w-full rounded-2xl border border-slate-300 px-3 py-2.5 text-sm outline-none focus:border-sky-500" placeholder="••••••••" />
            </div>
            <Link to="/payment" className="block w-full rounded-full bg-sky-600 px-4 py-3 text-center text-sm font-semibold text-white transition hover:bg-sky-700">
              Continue to Payment
            </Link>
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
