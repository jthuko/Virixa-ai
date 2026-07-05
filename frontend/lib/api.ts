const API_BASE_URL = process.env.NEXT_PUBLIC_API_URL || "http://127.0.0.1:5077";

export interface SubscriptionPlanDto {
  id: number;
  name: string;
  monthlyPrice: number;
  monthlyCredits: number;
  maxSocialAccounts: number;
  maxVideosPerDay: number;
  isActive: boolean;
  createdAt: string;
}

export async function fetchSubscriptionPlans(): Promise<SubscriptionPlanDto[]> {
  const response = await fetch(`${API_BASE_URL}/SubscriptionPlans`);
  if (!response.ok) {
    throw new Error("Failed to load subscription plans");
  }

  return response.json();
}
