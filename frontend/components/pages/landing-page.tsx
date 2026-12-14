import { Link } from "react-router-dom";
import { PageShell } from "../ui/page-shell";
import { SolutionCards } from "../ui/solution-cards";

const benefits = [
  ["Keep inquiries from getting lost", "Collect leads from manual entry, website forms and signed webhooks in one workspace."],
  ["Route leads consistently", "Score inquiries against your criteria and assign them to an eligible team member."],
  ["Review important decisions", "Require a person to approve a workflow step and inspect the recorded outcome."],
];

const questions = [
  ["Which lead sources are supported?", "LeadOps supports manual entry, server-side website forms and authenticated webhooks. Website and webhook setups require a signing key."],
  ["Who can see my leads?", "Access to the workspace is scoped to organization membership. Administrative actions require an authorized role."],
  ["How is usage tracked?", "The workspace shows the workflow allowance, reserved and consumed runs, and available AI credits. Production plans and pricing are pending."],
  ["Is AI available in production?", "The local test environment includes a development simulator for ambiguous inquiries. Production AI availability has yet to be announced."],
];

export function LandingPage() {
  return <PageShell>
    <header className="border-b border-slate-200 bg-white">
      <div className="mx-auto flex max-w-7xl flex-wrap items-center justify-between gap-4 px-6 py-5">
        <Link to="/" className="text-xl font-bold">Virixa <span className="text-sky-700">AI</span></Link>
        <nav aria-label="Main navigation" className="flex flex-wrap items-center gap-4 text-sm font-semibold">
          <a href="#solutions">Solutions</a><a href="#faq">FAQ</a><Link to="/login">Sign in</Link>
        </nav>
      </div>
    </header>
    <main id="main-content">
      <section className="border-b border-sky-100 bg-sky-50">
        <div className="mx-auto grid max-w-7xl items-center gap-12 px-6 py-16 lg:grid-cols-[1.2fr_1fr] lg:py-24">
          <div>
            <h1 className="max-w-3xl text-4xl font-semibold tracking-tight text-slate-950 sm:text-6xl">Automate your business. Not just your tasks.</h1>
            <p className="mt-5 max-w-xl text-lg leading-8 text-slate-700">LeadOps captures sales inquiries, qualifies them against your business rules, and sends them to the right person. Your team reviews decisions that require approval.</p>
            <div className="mt-7 flex flex-wrap gap-3">
              <Link to="/dashboard-preview" className="virixa-button">View product preview</Link>
              <Link to="/signup" className="virixa-button-secondary">Create an account</Link>
            </div>
          </div>
          <div className="virixa-panel">
            <h2 className="font-semibold text-slate-950">How an inquiry moves through LeadOps</h2>
            <ol className="mt-4 list-decimal space-y-3 pl-6 text-slate-700">
              <li>Capture the inquiry and its source.</li>
              <li>Apply your criteria and routing rules.</li>
              <li>Request approval when the workflow requires it.</li>
              <li>Record the assignment and the execution outcome.</li>
            </ol>
          </div>
        </div>
      </section>
      <section id="solutions" className="mx-auto max-w-7xl scroll-mt-6 px-6 py-14">
        <h2 className="text-3xl font-semibold tracking-tight">Business automation solutions</h2>
        <p className="mt-3 text-slate-700">LeadOps is the first solution. InvoiceOps and OnboardOps are upcoming.</p>
        <div className="mt-6"><SolutionCards /></div>
      </section>
      <section className="border-y border-slate-200 bg-white">
        <div className="mx-auto max-w-7xl px-6 py-14">
          <h2 className="text-3xl font-semibold tracking-tight">Give every inquiry a clear next step</h2>
          <dl className="mt-6 grid gap-6 sm:grid-cols-3">
            {benefits.map(([title, detail]) => <div key={title}>
              <dt className="font-semibold">{title}</dt><dd className="mt-2 text-slate-700">{detail}</dd>
            </div>)}
          </dl>
        </div>
      </section>
      <section id="faq" className="mx-auto max-w-7xl px-6 py-14">
        <h2 className="mb-5 text-3xl font-semibold tracking-tight">Frequently asked questions</h2>
        <div className="max-w-3xl divide-y divide-slate-200 border-y border-slate-200">
          {questions.map(([question, answer]) => <details key={question} className="py-4">
            <summary className="cursor-pointer font-semibold">{question}</summary><p className="mt-3 text-slate-700">{answer}</p>
          </details>)}
        </div>
        <div id="pricing" className="mt-8"><Link to="/contact" className="virixa-button-secondary">Ask about availability</Link></div>
      </section>
    </main>
    <footer className="border-t border-slate-200 bg-white">
      <nav aria-label="Footer" className="mx-auto flex max-w-7xl flex-wrap gap-5 px-6 py-6 text-sm text-slate-700">
        <Link to="/privacy-policy">Privacy Policy</Link><Link to="/terms">Terms of Service</Link><Link to="/contact">Contact</Link>
      </nav>
    </footer>
  </PageShell>;
}
