import { Link } from "react-router-dom";
import { PageShell } from "../ui/page-shell";
import { SectionHeading } from "../ui/section-heading";

import { SolutionCards } from "../ui/solution-cards";

const steps = [
  "Choose a business automation solution",
  "Connect your existing business systems",
  "Configure your business rules",
  "Activate and monitor your automation",
];

const features = [
  "Rules-first automation", "Selective AI processing", "Predictable usage costs",
  "Human approval checkpoints", "Complete execution history", "Business system integrations", "Organization-level security",
];

export function LandingPage() {
  return (
    <PageShell>
      <header className="border-b border-slate-200 bg-white">
        <div className="mx-auto flex max-w-7xl flex-wrap items-center justify-between gap-4 px-6 py-5 lg:px-8">
          <Link className="text-xl font-bold tracking-tight" to="/">Virixa<span className="text-sky-700"> AI</span></Link>
          <nav aria-label="Main navigation" className="flex flex-wrap items-center gap-5 text-sm font-semibold">
            <a className="hover:text-sky-700" href="#solutions">Solutions</a>
            <a className="hover:text-sky-700" href="#pricing">Pricing</a>
            <Link className="rounded-full border border-slate-300 px-4 py-2 hover:border-sky-600" to="/login">Sign in</Link>
          </nav>
        </div>
      </header>

      <main>
        <section className="bg-slate-950 text-white">
          <div className="mx-auto grid max-w-7xl gap-12 px-6 py-20 lg:grid-cols-[1.15fr_0.85fr] lg:items-center lg:px-8 lg:py-28">
            <div>
              <p className="text-sm font-semibold text-sky-300">Business workflow automation</p>
              <h1 className="mt-4 max-w-xl text-5xl font-semibold tracking-tight sm:text-6xl">Automate your business. Not just your tasks.</h1>
              <p className="mt-6 max-w-xl text-lg leading-8 text-slate-300">Virixa AI combines business rules and selective AI to streamline repetitive operations while keeping your team in control.</p>
              <div className="mt-8 flex flex-wrap gap-3">
                <a href="#solutions" className="rounded-full bg-sky-300 px-5 py-3 font-semibold text-slate-950 hover:bg-sky-200">Explore solutions</a>
                <Link to="/dashboard-preview" className="rounded-full border border-slate-600 px-5 py-3 font-semibold hover:border-sky-300">View dashboard preview</Link>
              </div>
            </div>
            <div className="rounded-3xl border border-slate-700 bg-slate-900 p-6 sm:p-8">
              <p className="font-semibold text-sky-300">Example LeadOps workflow</p>
              <ol className="mt-5 space-y-3">
                {["Capture a lead", "Evaluate qualification rules", "Request approval when required", "Assign and record the outcome"].map((step, index) => (
                  <li key={step} className="flex items-center gap-4 rounded-xl border border-slate-700 px-4 py-3">
                    <span className="text-sm tabular-nums text-sky-300">{index + 1}.</span>{step}
                  </li>
                ))}
              </ol>
            </div>
          </div>
        </section>

        <section id="solutions" className="mx-auto max-w-7xl scroll-mt-6 px-6 py-16 lg:px-8">
          <SectionHeading eyebrow="Solutions" title="Business automation solutions" description="Choose a solution built around a specific business process." />
          <div className="mt-8"><SolutionCards /></div>
        </section>

        <section className="border-y border-slate-200 bg-white">
          <div className="mx-auto grid max-w-7xl gap-10 px-6 py-14 md:grid-cols-2 lg:px-8">
            <div>
              <h2 className="text-3xl font-semibold tracking-tight">How it works</h2>
              <ol className="mt-5 list-decimal space-y-3 pl-6 text-slate-700">
                {steps.map((step) => <li key={step}>{step}</li>)}
              </ol>
            </div>
            <div>
              <h2 className="text-3xl font-semibold tracking-tight">Why Virixa AI</h2>
              <p className="mt-3 text-slate-600">What we’re building into the platform.</p>
              <ul className="mt-4 grid gap-2 text-slate-700 sm:grid-cols-2">
                {features.map((feature) => <li key={feature} className="border-l-2 border-sky-300 pl-3">{feature}</li>)}
              </ul>
            </div>
          </div>
        </section>

        <section id="pricing" className="mx-auto max-w-7xl scroll-mt-6 px-6 py-16 lg:px-8">
          <div className="rounded-2xl border border-sky-200 bg-sky-50 p-7 sm:p-10">
            <h2 className="text-3xl font-semibold tracking-tight">Pricing</h2>
            <p className="mt-3 max-w-2xl text-slate-700">Business automation pricing will be announced before subscriptions open. Plans will include defined workflow and AI usage allowances.</p>
          </div>
        </section>
      </main>

      <footer className="border-t border-slate-200 bg-white">
        <div className="mx-auto flex max-w-7xl flex-wrap justify-between gap-4 px-6 py-6 text-sm text-slate-700 lg:px-8">
          <span>Virixa AI</span>
          <nav aria-label="Footer" className="flex flex-wrap gap-4">
            <Link to="/privacy-policy">Privacy Policy</Link>
            <Link to="/terms">Terms of Service</Link>
            <Link to="/contact">Contact</Link>
          </nav>
        </div>
      </footer>
    </PageShell>
  );
}
