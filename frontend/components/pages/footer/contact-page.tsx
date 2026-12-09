import { Link } from "react-router-dom";
import { PageShell } from "../../ui/page-shell";

export function ContactPage() {
  return (
    <PageShell>
      <div className="mx-auto flex max-w-4xl flex-col gap-6 px-6 py-16 lg:px-8">
        <Link to="/" className="text-sm font-medium text-sky-700">← Back home</Link>
        <div className="rounded-[2rem] border border-slate-200 bg-white p-8 shadow-sm">
          <h1 className="text-3xl font-semibold tracking-tight text-slate-950">Contact Us</h1>
          <p className="mt-4 text-lg leading-8 text-slate-600">Contact details will be published when business subscriptions open.</p>
        </div>
      </div>
    </PageShell>
  );
}
