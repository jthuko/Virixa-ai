import { useEffect, useMemo, useState } from "react";
import { Link } from "react-router-dom";
import { PageShell } from "../ui/page-shell";
import { SectionHeading } from "../ui/section-heading";
import { pricingPlans } from "../data/pricing";
import { fetchSubscriptionPlans, type SubscriptionPlanDto } from "../../lib/api";
import { isDevModeEnabled } from "../../lib/dev-auth";

const steps = [
  {
    title: "Describe your workflow",
    description: "Tell Virixa AI what kind of video system you want to automate.",
  },
  {
    title: "Let the system build",
    description: "The platform sets up the content logic, publishing steps, and scheduling.",
  },
  {
    title: "Launch and improve",
    description: "Review results and let the system keep getting smarter over time.",
  },
];

const features = [
  {
    title: "Self-building workflows",
    description: "Turn a simple idea into a repeatable video automation system.",
  },
  {
    title: "Adaptive content logic",
    description: "Generate smarter variations based on trends and performance signals.",
  },
  {
    title: "Launch-ready delivery",
    description: "Publish polished short-form video assets across your channels.",
  },
];

export function LandingPage() {
  const [subscriptionPlans, setSubscriptionPlans] = useState<SubscriptionPlanDto[]>([]);
  const [plansError, setPlansError] = useState<string | null>(null);
  const devModeEnabled = isDevModeEnabled();

  useEffect(() => {
    let isMounted = true;

    fetchSubscriptionPlans()
      .then((plans) => {
        if (isMounted) {
          setSubscriptionPlans(plans);
          setPlansError(null);
        }
      })
      .catch(() => {
        if (isMounted) {
          setPlansError("Using local pricing copy while the backend is unavailable.");
        }
      });

    return () => {
      isMounted = false;
    };
  }, []);

  const tiers = useMemo(() => {
    const plans = subscriptionPlans.length > 0 ? subscriptionPlans : [];

    const fallbackTiers = [
      {
        key: "starter",
        name: "Starter",
        price: pricingPlans.starter.price,
        description: pricingPlans.starter.description,
        perks: pricingPlans.starter.perks,
        featured: false,
      },
      {
        key: "growth",
        name: "Growth",
        price: pricingPlans.growth.price,
        description: pricingPlans.growth.description,
        perks: pricingPlans.growth.perks,
        featured: true,
      },
      {
        key: "scale",
        name: "Scale",
        price: pricingPlans.scale.price,
        description: pricingPlans.scale.description,
        perks: pricingPlans.scale.perks,
        featured: false,
      },
    ];

    if (plans.length === 0) {
      return fallbackTiers;
    }

    return plans.map((plan, index) => ({
      key: plan.name.toLowerCase(),
      name: plan.name,
      price: `$${plan.monthlyPrice.toFixed(0)}/month`,
      description: `${plan.monthlyCredits} monthly credits • ${plan.maxSocialAccounts} social account${plan.maxSocialAccounts === 1 ? "" : "s"}`,
      perks: [
        `${plan.monthlyCredits} monthly credits`,
        `${plan.maxSocialAccounts} social account${plan.maxSocialAccounts === 1 ? "" : "s"}`,
        `${plan.maxVideosPerDay} video${plan.maxVideosPerDay === 1 ? "" : "s"} per day`,
        "Priority onboarding",
        "Usage analytics",
      ],
      featured: index === 1,
    }));
  }, [subscriptionPlans]);
  return (
    <PageShell>
      <header className="mx-auto flex max-w-7xl items-center justify-between px-6 py-6 lg:px-8">
        <Link to="/" className="text-xl font-semibold tracking-tight text-slate-950">
          Virixa AI
        </Link>
        <div className="flex items-center gap-3">
          <Link
            to="/login"
            className="rounded-full border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 transition hover:border-sky-400 hover:text-sky-700"
          >
            Login
          </Link>
          <Link
            to="/signup"
            className="rounded-full bg-sky-600 px-4 py-2 text-sm font-medium text-white transition hover:bg-sky-700"
          >
            Choose Your Plan
          </Link>
        </div>
      </header>

      <main className="mx-auto flex max-w-7xl flex-col gap-24 px-6 pb-20 lg:px-8">
        <section className="grid items-center gap-10 py-8 lg:grid-cols-[1.1fr_0.9fr] lg:py-16">
          <div className="max-w-2xl space-y-8">
            <div className="inline-flex items-center rounded-full border border-sky-200 bg-white/80 px-3 py-1 text-sm font-medium text-sky-700 shadow-sm">
              AI video automation for modern teams
            </div>
            <div className="space-y-5">
              <h1 className="text-4xl font-semibold tracking-tight text-slate-950 sm:text-5xl lg:text-6xl">
                Build your next growth engine with Virixa AI.
              </h1>
              <p className="max-w-xl text-lg leading-8 text-slate-600">
                Launch polished short-form video systems that continuously learn and publish with less manual effort.
              </p>
            </div>
            <div className="flex flex-col gap-3 sm:flex-row">
              <Link
                to="/signup"
                className="rounded-full bg-sky-600 px-6 py-3 text-center text-sm font-semibold text-white transition hover:bg-sky-700"
              >
                Choose Your Plan
              </Link>
              <Link
                to="/dashboard-preview"
                className="rounded-full border border-slate-300 bg-white px-6 py-3 text-center text-sm font-semibold text-slate-700 transition hover:border-sky-400 hover:text-sky-700"
              >
                View Dashboard Preview
              </Link>
            </div>
          </div>

          <div className="rounded-[2rem] border border-slate-200 bg-slate-950 p-5 text-white shadow-2xl shadow-sky-200/60">
            <div className="rounded-[1.5rem] border border-white/10 bg-gradient-to-br from-slate-900 via-slate-900 to-sky-950 p-6">
              <div className="mb-5 flex items-center justify-between text-sm text-slate-400">
                <span className="rounded-full bg-sky-500/20 px-3 py-1 text-sky-200">Self-building system</span>
                <span>virixa-ai.com</span>
              </div>
              <div className="space-y-3">
                {[
                  ["Auto brief generation", "Ready"],
                  ["Scene planning", "Live"],
                  ["Multi-channel publishing", "Optimizing"],
                ].map(([label, status]) => (
                  <div key={label} className="flex items-center justify-between rounded-2xl border border-white/10 bg-white/5 px-4 py-3">
                    <span>{label}</span>
                    <span className="rounded-full bg-emerald-500/20 px-2.5 py-1 text-xs font-medium text-emerald-300">
                      {status}
                    </span>
                  </div>
                ))}
              </div>
            </div>
          </div>
        </section>

        <section className="space-y-8">
          <SectionHeading
            eyebrow="How it works"
            title="From a simple idea to a self-running automation system"
            description="Virixa AI removes the complexity from building repeatable video pipelines that feel effortless to manage."
          />
          <div className="grid gap-6 md:grid-cols-3">
            {steps.map((step, index) => (
              <div key={step.title} className="rounded-3xl border border-slate-200 bg-white p-6 shadow-sm">
                <div className="mb-5 flex h-10 w-10 items-center justify-center rounded-full bg-sky-100 text-sm font-semibold text-sky-700">
                  0{index + 1}
                </div>
                <h3 className="text-xl font-semibold text-slate-900">{step.title}</h3>
                <p className="mt-3 leading-7 text-slate-600">{step.description}</p>
              </div>
            ))}
          </div>
        </section>

        <section className="space-y-8">
          <SectionHeading
            eyebrow="Features"
            title="Built for clarity, consistency, and momentum"
            description="The platform supports ambitious teams without adding operational friction."
          />
          <div className="grid gap-6 md:grid-cols-3">
            {features.map((feature) => (
              <div key={feature.title} className="rounded-3xl border border-slate-200 bg-white p-6 shadow-sm">
                <div className="mb-4 h-12 w-12 rounded-2xl bg-slate-950" />
                <h3 className="text-xl font-semibold text-slate-900">{feature.title}</h3>
                <p className="mt-3 leading-7 text-slate-600">{feature.description}</p>
              </div>
            ))}
          </div>
        </section>

        <section className="space-y-8">
          <SectionHeading
            eyebrow="Pricing"
            title="Simple plans for every stage of growth"
            description="Virixa AI uses prepaid credits for every video because each generation has real processing costs."
          />
          {plansError ? <p className="text-sm text-slate-500">{plansError}</p> : null}
          <div className="grid gap-6 lg:grid-cols-3">
            {tiers.map((tier) => (
              <div key={tier.name} className={`rounded-3xl border p-6 shadow-sm ${tier.featured ? "border-sky-400 bg-slate-950 text-white" : "border-slate-200 bg-white text-slate-900"}`}>
                <div className="flex items-center justify-between">
                  <h3 className="text-xl font-semibold">{tier.name}</h3>
                  {tier.featured ? <span className="rounded-full bg-sky-500/20 px-3 py-1 text-sm text-sky-200">Most popular</span> : null}
                </div>
                <p className={`mt-3 leading-7 ${tier.featured ? "text-slate-300" : "text-slate-600"}`}>{tier.description}</p>
                <div className="mt-6 text-4xl font-semibold">{tier.price}</div>
                <ul className={`mt-6 space-y-3 text-sm ${tier.featured ? "text-slate-300" : "text-slate-600"}`}>
                  {tier.perks.map((perk) => (
                    <li key={perk} className="flex items-center gap-2">
                      <span className="text-sky-500">•</span>
                      <span>{perk}</span>
                    </li>
                  ))}
                </ul>
                <Link
                  to={`/signup?plan=${tier.key}`}
                  className={`mt-6 inline-flex rounded-full px-4 py-2 text-sm font-semibold transition ${tier.featured ? "bg-sky-500 text-white hover:bg-sky-400" : "bg-slate-950 text-white hover:bg-sky-700"}`}
                >
                  Choose {tier.name}
                </Link>
              </div>
            ))}
          </div>
        </section>
      </main>

      <footer className="border-t border-slate-200 bg-white/80">
        <div className="mx-auto flex max-w-7xl flex-col gap-3 px-6 py-8 text-sm text-slate-600 sm:flex-row sm:items-center sm:justify-between lg:px-8">
          <p>© 2026 Virixa AI. Built for the future of automation.</p>
          <div className="flex gap-4">
            <Link to="/privacy-policy" className="transition hover:text-sky-600">Privacy Policy</Link>
            <Link to="/terms" className="transition hover:text-sky-600">Terms of Service</Link>
            <Link to="/contact" className="transition hover:text-sky-600">Contact Us</Link>
          </div>
        </div>
      </footer>
    </PageShell>
  );
}
