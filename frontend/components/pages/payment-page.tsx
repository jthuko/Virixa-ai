import { Link } from "react-router-dom";
import { PageShell } from "../ui/page-shell";

export function PaymentPage() {
  return (
    <PageShell>
      <div className="mx-auto flex min-h-screen max-w-6xl items-center justify-center px-6 py-16 lg:px-8">
        <div className="grid w-full gap-8 rounded-[2rem] border border-slate-200 bg-white p-8 shadow-sm lg:grid-cols-[0.9fr_1.1fr] lg:p-10">
          <div className="space-y-4">
            <p className="text-sm font-semibold uppercase tracking-[0.35em] text-sky-600">Payment</p>
            <h1 className="text-3xl font-semibold tracking-tight text-slate-950">Complete your subscription</h1>
            <p className="text-lg leading-8 text-slate-600">
              Checkout is placeholder-only for now. This screen is ready for Stripe integration later.
            </p>
            <div className="rounded-2xl border border-slate-200 bg-slate-50 p-4">
              <p className="text-sm font-semibold text-slate-900">Selected plan</p>
              <p className="mt-1 text-sm text-slate-600">Growth — $79/month</p>
              <p className="mt-1 text-sm text-slate-600">120 AI video credits • 3 social accounts</p>
            </div>
          </div>

          <div className="rounded-3xl border border-slate-200 bg-slate-50 p-6">
            <div className="space-y-4">
              <div>
                <label className="mb-2 block text-sm font-medium text-slate-700">Cardholder name</label>
                <input className="w-full rounded-2xl border border-slate-300 px-3 py-2.5 text-sm outline-none focus:border-sky-500" placeholder="Jordan Lee" />
              </div>
              <div>
                <label className="mb-2 block text-sm font-medium text-slate-700">Card number</label>
                <input className="w-full rounded-2xl border border-slate-300 px-3 py-2.5 text-sm outline-none focus:border-sky-500" placeholder="4242 4242 4242 4242" />
              </div>
              <div className="grid gap-4 sm:grid-cols-2">
                <div>
                  <label className="mb-2 block text-sm font-medium text-slate-700">Expiry</label>
                  <input className="w-full rounded-2xl border border-slate-300 px-3 py-2.5 text-sm outline-none focus:border-sky-500" placeholder="MM/YY" />
                </div>
                <div>
                  <label className="mb-2 block text-sm font-medium text-slate-700">CVC</label>
                  <input className="w-full rounded-2xl border border-slate-300 px-3 py-2.5 text-sm outline-none focus:border-sky-500" placeholder="123" />
                </div>
              </div>
              <Link to="/dashboard" className="block w-full rounded-full bg-sky-600 px-4 py-3 text-center text-sm font-semibold text-white transition hover:bg-sky-700">
                Pay and Continue
              </Link>
            </div>
          </div>
        </div>
      </div>
    </PageShell>
  );
}
