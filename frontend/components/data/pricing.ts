export type PlanKey = "starter" | "growth" | "scale";

export const pricingPlans: Record<
  PlanKey,
  {
    name: string;
    price: string;
    description: string;
    perks: string[];
    credits: string;
    socialAccounts: string;
  }
> = {
  starter: {
    name: "Starter",
    price: "$29/month",
    description: "For creators testing AI video automation.",
    perks: ["30 AI video credits", "1 social account", "1 video/day"],
    credits: "30 AI video credits",
    socialAccounts: "1 social account",
  },
  growth: {
    name: "Growth",
    price: "$79/month",
    description: "For brands posting consistently.",
    perks: ["120 AI video credits", "3 social accounts", "3 videos/day"],
    credits: "120 AI video credits",
    socialAccounts: "3 social accounts",
  },
  scale: {
    name: "Scale",
    price: "$149/month",
    description: "For teams scaling short-form content.",
    perks: ["300 AI video credits", "5 social accounts", "5 videos/day"],
    credits: "300 AI video credits",
    socialAccounts: "5 social accounts",
  },
};

export function getPlanByKey(plan: string | null | undefined) {
  const normalized = plan?.toLowerCase();

  if (normalized === "starter" || normalized === "growth" || normalized === "scale") {
    return pricingPlans[normalized as PlanKey];
  }

  return pricingPlans.starter;
}
