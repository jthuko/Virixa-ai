"use client";

import { FormEvent, useEffect, useState } from "react";

const steps = [
  {
    title: "Describe your workflow",
    description:
      "Tell Virixa AI what kind of video or content system you want to automate.",
  },
  {
    title: "Let the system build",
    description:
      "Our AI assembles the workflow, prompts, and delivery logic in the background.",
  },
  {
    title: "Launch and improve",
    description:
      "Review results, refine the process, and let the automation continuously optimize.",
  },
];

const features = [
  {
    title: "Self-building workflows",
    description:
      "From brief to execution, the platform turns your ideas into repeatable automation.",
  },
  {
    title: "Adaptive content logic",
    description:
      "Generate smarter variations that improve based on trends, performance, and feedback.",
  },
  {
    title: "Launch-ready delivery",
    description:
      "Publish polished video assets across channels with minimal manual effort.",
  },
];

const tiers = [
  {
    name: "Starter",
    price: "$29/month",
    description: "For creators testing AI video automation.",
    perks: [
      "30 AI video credits/month",
      "1 social account",
      "Up to 1 video per day",
      "AI script generation",
      "Auto-publishing",
      "Basic support",
    ],
    featured: false,
  },
  {
    name: "Growth",
    price: "$79/month",
    description: "For brands posting consistently.",
    perks: [
      "120 AI video credits/month",
      "Up to 3 social accounts",
      "Up to 3 videos per day",
      "Advanced AI content generation",
      "Priority generation queue",
      "Email support",
    ],
    featured: true,
  },
  {
    name: "Pro",
    price: "$149/month",
    description: "For teams scaling short-form content.",
    perks: [
      "300 AI video credits/month",
      "Up to 5 social accounts",
      "Up to 5 videos per day",
      "Analytics dashboard",
      "Premium content templates",
      "Priority support",
    ],
    featured: false,
  },
];

function SectionHeading({
  eyebrow,
  title,
  description,
}: {
  eyebrow: string;
  title: string;
  description: string;
}) {
  return (
    <div className="max-w-2xl space-y-3">
      <p className="text-sm font-semibold uppercase tracking-[0.35em] text-sky-600 dark:text-sky-400">
        {eyebrow}
      </p>
      <h2 className="text-3xl font-semibold tracking-tight text-slate-900 dark:text-slate-100 sm:text-4xl">
        {title}
      </h2>
      <p className="text-lg leading-8 text-slate-600 dark:text-slate-400">
        {description}
      </p>
    </div>
  );
}

export default function VirixaLanding() {
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const [theme, setTheme] = useState<"light" | "dark">("light");
  const [formState, setFormState] = useState({ name: "", email: "" });
  const [submitted, setSubmitted] = useState(false);

  useEffect(() => {
    const storedTheme = window.localStorage.getItem("virixa-theme") as
      | "light"
      | "dark"
      | null;
    if (storedTheme) {
      setTheme(storedTheme);
      document.documentElement.classList.toggle("dark", storedTheme === "dark");
      return;
    }

    const prefersDark = window.matchMedia("(prefers-color-scheme: dark)").matches;
    setTheme(prefersDark ? "dark" : "light");
    document.documentElement.classList.toggle("dark", prefersDark);
  }, []);

  useEffect(() => {
    document.documentElement.classList.toggle("dark", theme === "dark");
    window.localStorage.setItem("virixa-theme", theme);
  }, [theme]);

  const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setSubmitted(true);
    setFormState({ name: "", email: "" });
  };

  return (
    <div className="min-h-screen bg-[radial-gradient(circle_at_top_left,_rgba(167,139,250,0.16),_transparent_32%),linear-gradient(135deg,_#f8f7ff_0%,_#f5f7ff_100%)] text-slate-900 transition-colors duration-300 dark:bg-[radial-gradient(circle_at_top_left,_rgba(139,92,246,0.24),_transparent_32%),linear-gradient(135deg,_#09090f_0%,_#111827_100%)] dark:text-slate-100">
      <header className="mx-auto flex max-w-7xl items-center justify-between px-6 py-6 lg:px-8">
        <a href="#hero" className="text-xl font-semibold tracking-tight text-slate-950 dark:text-white">
          Virixa AI
        </a>

        <nav className="hidden items-center gap-6 text-sm font-medium text-slate-600 dark:text-slate-300 md:flex">
          <a href="#how-it-works" className="transition hover:text-violet-600 dark:hover:text-violet-400">
            How it works
          </a>
          <a href="#features" className="transition hover:text-violet-600 dark:hover:text-violet-400">
            Features
          </a>
          <a href="#pricing" className="transition hover:text-violet-600 dark:hover:text-violet-400">
            Pricing
          </a>
        </nav>

        <div className="flex items-center gap-3">
          <button
            type="button"
            onClick={() => setTheme(theme === "light" ? "dark" : "light")}
            className="rounded-full border border-slate-300 bg-white/80 px-3 py-2 text-sm font-medium text-slate-700 transition hover:border-violet-400 hover:text-violet-700 dark:border-slate-700 dark:bg-slate-900 dark:text-slate-200"
            aria-label="Toggle color theme"
          >
            {theme === "light" ? "🌙" : "☀️"}
          </button>
          <a
            href="#signup"
            className="hidden rounded-full border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 transition hover:border-violet-400 hover:text-violet-700 dark:border-slate-700 dark:text-slate-200 sm:inline-flex"
          >
            Log in
          </a>
          <a
            href="#signup"
            className="rounded-full bg-slate-950 px-4 py-2 text-sm font-medium text-white transition hover:bg-violet-600 dark:bg-violet-600 dark:hover:bg-violet-500"
          >
            Sign up
          </a>
          <button
            type="button"
            className="rounded-full border border-slate-300 p-2 text-slate-700 transition hover:border-violet-400 hover:text-violet-700 dark:border-slate-700 dark:text-slate-200 md:hidden"
            onClick={() => setMobileMenuOpen((open) => !open)}
            aria-label="Toggle navigation menu"
          >
            ☰
          </button>
        </div>
      </header>

      {mobileMenuOpen ? (
        <div className="mx-6 rounded-2xl border border-slate-200 bg-white/90 p-4 shadow-sm backdrop-blur dark:border-slate-800 dark:bg-slate-900/90 md:hidden">
          <div className="flex flex-col gap-3 text-sm font-medium text-slate-700 dark:text-slate-200">
            <a href="#how-it-works" onClick={() => setMobileMenuOpen(false)}>
              How it works
            </a>
            <a href="#features" onClick={() => setMobileMenuOpen(false)}>
              Features
            </a>
            <a href="#pricing" onClick={() => setMobileMenuOpen(false)}>
              Pricing
            </a>
            <a href="#signup" onClick={() => setMobileMenuOpen(false)}>
              Sign up
            </a>
          </div>
        </div>
      ) : null}

      <main className="mx-auto flex max-w-7xl flex-col gap-24 px-6 pb-20 lg:px-8">
        <section id="hero" className="grid items-center gap-10 py-8 lg:grid-cols-[1.1fr_0.9fr] lg:py-16">
          <div className="max-w-2xl space-y-8">
            <div className="inline-flex items-center rounded-full border border-violet-200 bg-white/80 px-3 py-1 text-sm font-medium text-violet-700 shadow-sm dark:border-violet-400/30 dark:bg-slate-900/70 dark:text-violet-300">
              AI video automation for modern teams
            </div>
            <div className="space-y-5">
              <h1 className="text-4xl font-semibold tracking-tight text-slate-950 dark:text-white sm:text-5xl lg:text-6xl">
                Build your next growth engine with Virixa AI.
              </h1>
              <p className="max-w-xl text-lg leading-8 text-slate-600 dark:text-slate-400">
                Virixa AI helps ambitious brands turn ideas into autonomous video workflows that learn, adapt, and scale on their own.
              </p>
            </div>
            <div className="flex flex-col gap-3 sm:flex-row">
              <a
                href="#signup"
                className="rounded-full bg-violet-600 px-6 py-3 text-center text-sm font-semibold text-white transition hover:bg-violet-700"
              >
                Choose Your Plan
              </a>
              <a
                href="#how-it-works"
                className="rounded-full border border-slate-300 bg-white px-6 py-3 text-center text-sm font-semibold text-slate-700 transition hover:border-violet-400 hover:text-violet-700 dark:border-slate-700 dark:bg-slate-900 dark:text-slate-200"
              >
                See how it works
              </a>
            </div>
            <div className="flex flex-wrap gap-6 text-sm text-slate-600 dark:text-slate-400">
              <div>
                <p className="text-2xl font-semibold text-slate-950 dark:text-white">24/7</p>
                <p>Automation coverage</p>
              </div>
              <div>
                <p className="text-2xl font-semibold text-slate-950 dark:text-white">4x</p>
                <p>Faster campaign cycles</p>
              </div>
              <div>
                <p className="text-2xl font-semibold text-slate-950 dark:text-white">100%</p>
                <p>Built for scale</p>
              </div>
            </div>
          </div>

          <div className="rounded-[2rem] border border-slate-200 bg-slate-950 p-5 text-white shadow-2xl shadow-violet-200/60 transition-transform duration-300 hover:-translate-y-1 dark:border-slate-800 dark:shadow-violet-900/30">
            <div className="rounded-[1.5rem] border border-white/10 bg-gradient-to-br from-slate-900 via-slate-900 to-violet-950 p-6">
              <div className="mb-5 flex items-center justify-between text-sm text-slate-400">
                <span className="rounded-full bg-violet-500/20 px-3 py-1 text-violet-200">
                  Self-building system
                </span>
                <span>virixa-ai.com</span>
              </div>
              <div className="space-y-3">
                {[
                  ["Auto brief generation", "Ready"],
                  ["Scene planning", "Live"],
                  ["Multi-channel publishing", "Optimizing"],
                ].map(([label, status]) => (
                  <div
                    key={label}
                    className="flex items-center justify-between rounded-2xl border border-white/10 bg-white/5 px-4 py-3"
                  >
                    <span>{label}</span>
                    <span className="rounded-full bg-emerald-500/20 px-2.5 py-1 text-xs font-medium text-emerald-300">
                      {status}
                    </span>
                  </div>
                ))}
              </div>
              <div className="mt-6 rounded-2xl border border-violet-400/30 bg-violet-500/10 p-4 text-sm text-slate-300">
                “Your content engine becomes smarter with every launch.”
              </div>
            </div>
          </div>
        </section>

        <section id="how-it-works" className="space-y-8">
          <SectionHeading
            eyebrow="How it works"
            title="From a simple idea to a self-running automation system"
            description="Virixa AI removes the complexity from creating repeatable video pipelines that feel effortless to manage."
          />
          <div className="grid gap-6 md:grid-cols-3">
            {steps.map((step, index) => (
              <div
                key={step.title}
                className="rounded-3xl border border-slate-200 bg-white p-6 shadow-sm transition-transform duration-300 hover:-translate-y-1 dark:border-slate-800 dark:bg-slate-900"
              >
                <div className="mb-5 flex h-10 w-10 items-center justify-center rounded-full bg-violet-100 text-sm font-semibold text-violet-700 dark:bg-violet-500/20 dark:text-violet-300">
                  0{index + 1}
                </div>
                <h3 className="text-xl font-semibold text-slate-900 dark:text-white">{step.title}</h3>
                <p className="mt-3 leading-7 text-slate-600 dark:text-slate-400">{step.description}</p>
              </div>
            ))}
          </div>
        </section>

        <section id="features" className="space-y-8">
          <SectionHeading
            eyebrow="Features"
            title="Designed for teams who want speed, clarity, and momentum"
            description="The platform is built to support ambitious operations without adding friction to your workflow."
          />
          <div className="grid gap-6 md:grid-cols-3">
            {features.map((feature) => (
              <div
                key={feature.title}
                className="rounded-3xl border border-slate-200 bg-white p-6 shadow-sm transition-transform duration-300 hover:-translate-y-1 dark:border-slate-800 dark:bg-slate-900"
              >
                <div className="mb-4 h-12 w-12 rounded-2xl bg-slate-950 dark:bg-violet-600" />
                <h3 className="text-xl font-semibold text-slate-900 dark:text-white">{feature.title}</h3>
                <p className="mt-3 leading-7 text-slate-600 dark:text-slate-400">{feature.description}</p>
              </div>
            ))}
          </div>
        </section>

        <section id="pricing" className="space-y-8">
          <SectionHeading
            eyebrow="Pricing"
            title="Simple plans for every stage of growth"
            description="Whether you are launching your first workflow or operating at enterprise scale, Virixa AI adapts with you."
          />
          <div className="grid gap-6 lg:grid-cols-3">
            {tiers.map((tier) => (
              <div
                key={tier.name}
                className={`rounded-3xl border p-6 shadow-sm transition-transform duration-300 hover:-translate-y-1 ${
                  tier.featured
                    ? "border-sky-400 bg-slate-950 text-white dark:border-sky-500"
                    : "border-slate-200 bg-white text-slate-900 dark:border-slate-800 dark:bg-slate-900 dark:text-slate-100"
                }`}
              >
                <div className="flex items-center justify-between">
                  <h3 className="text-xl font-semibold">{tier.name}</h3>
                  {tier.featured ? (
                    <span className="rounded-full bg-sky-500/20 px-3 py-1 text-sm text-sky-200">
                      Most popular
                    </span>
                  ) : null}
                </div>
                <p className={`mt-3 leading-7 ${tier.featured ? "text-slate-300" : "text-slate-600 dark:text-slate-400"}`}>
                  {tier.description}
                </p>
                <div className="mt-6 text-4xl font-semibold">{tier.price}</div>
                <ul className={`mt-6 space-y-3 text-sm ${tier.featured ? "text-slate-300" : "text-slate-600 dark:text-slate-400"}`}>
                  {tier.perks.map((perk) => (
                    <li key={perk} className="flex items-center gap-2">
                      <span className="text-sky-500">•</span>
                      <span>{perk}</span>
                    </li>
                  ))}
                </ul>
              </div>
            ))}
          </div>
          <p className="text-sm leading-7 text-slate-600 dark:text-slate-400">
            Need more videos? Additional credit packs will be available. One standard video uses one credit.
          </p>
        </section>

        <section id="signup" className="rounded-[2rem] border border-slate-200 bg-white p-8 shadow-sm sm:p-10 dark:border-slate-800 dark:bg-slate-900">
          <div className="grid gap-8 lg:grid-cols-[1fr_0.85fr] lg:items-center">
            <div className="max-w-2xl space-y-3">
              <p className="text-sm font-semibold uppercase tracking-[0.35em] text-violet-600 dark:text-violet-400">
                Ready to launch?
              </p>
              <h2 className="text-3xl font-semibold tracking-tight text-slate-950 dark:text-white sm:text-4xl">
                Start building your autonomous content system today.
              </h2>
              <p className="text-lg leading-8 text-slate-600 dark:text-slate-400">
                Join the waitlist for Virixa AI and be first to experience the next generation of AI video automation at virixa-ai.com.
              </p>
            </div>

            <form onSubmit={handleSubmit} className="space-y-4 rounded-3xl border border-slate-200 bg-slate-50 p-5 dark:border-slate-800 dark:bg-slate-950/70">
              <div>
                <label htmlFor="name" className="mb-2 block text-sm font-medium text-slate-700 dark:text-slate-300">
                  Name
                </label>
                <input
                  id="name"
                  type="text"
                  required
                  value={formState.name}
                  onChange={(event) => setFormState((current) => ({ ...current, name: event.target.value }))}
                  className="w-full rounded-2xl border border-slate-300 bg-white px-3 py-2 text-sm outline-none ring-0 transition focus:border-violet-500 dark:border-slate-700 dark:bg-slate-900"
                  placeholder="Ava Chen"
                />
              </div>
              <div>
                <label htmlFor="email" className="mb-2 block text-sm font-medium text-slate-700 dark:text-slate-300">
                  Work email
                </label>
                <input
                  id="email"
                  type="email"
                  required
                  value={formState.email}
                  onChange={(event) => setFormState((current) => ({ ...current, email: event.target.value }))}
                  className="w-full rounded-2xl border border-slate-300 bg-white px-3 py-2 text-sm outline-none transition focus:border-violet-500 dark:border-slate-700 dark:bg-slate-900"
                  placeholder="you@company.com"
                />
              </div>
              <button
                type="submit"
                className="w-full rounded-full bg-slate-950 px-4 py-3 text-sm font-semibold text-white transition hover:bg-violet-600 dark:bg-violet-600 dark:hover:bg-violet-500"
              >
                Request early access
              </button>
              {submitted ? (
                <p className="text-sm text-emerald-600 dark:text-emerald-400">
                  Thanks! We will be in touch with early access details soon.
                </p>
              ) : null}
            </form>
          </div>
        </section>
      </main>

      <footer className="border-t border-slate-200 bg-white/80 dark:border-slate-800 dark:bg-slate-950/70">
        <div className="mx-auto flex max-w-7xl flex-col gap-3 px-6 py-8 text-sm text-slate-600 dark:text-slate-400 sm:flex-row sm:items-center sm:justify-between lg:px-8">
          <p>© 2026 Virixa AI. Built for the future of automation.</p>
          <div className="flex gap-4">
            <a href="#hero" className="transition hover:text-violet-600 dark:hover:text-violet-400">
              Home
            </a>
            <a href="#pricing" className="transition hover:text-violet-600 dark:hover:text-violet-400">
              Pricing
            </a>
            <a href="#signup" className="transition hover:text-violet-600 dark:hover:text-violet-400">
              Contact
            </a>
          </div>
        </div>
      </footer>
    </div>
  );
}
