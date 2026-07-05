const STORAGE_KEYS = {
  users: "virixa-dev-users",
  session: "virixa-dev-session",
  selectedPlan: "virixa-dev-selected-plan",
} as const;

export type DevPlanKey = "starter" | "growth" | "scale";

export interface DevUser {
  id: string;
  name: string;
  email: string;
  password: string;
  planKey: DevPlanKey;
  subscriptionActive: boolean;
  createdAt: string;
}

export interface DevPlanOption {
  key: DevPlanKey;
  label: string;
  description: string;
  price: string;
}

const seededUsers: Array<Omit<DevUser, "id" | "createdAt">> = [
  {
    name: "Starter Test User",
    email: "test-starter@virixa-ai.com",
    password: "TestPassword123!",
    planKey: "starter",
    subscriptionActive: true,
  },
  {
    name: "Growth Test User",
    email: "test-growth@virixa-ai.com",
    password: "TestPassword123!",
    planKey: "growth",
    subscriptionActive: true,
  },
  {
    name: "Scale Test User",
    email: "test-scale@virixa-ai.com",
    password: "TestPassword123!",
    planKey: "scale",
    subscriptionActive: true,
  },
];

function readStorage<T>(key: string): T | null {
  if (typeof window === "undefined") {
    return null;
  }

  try {
    const storedValue = window.localStorage.getItem(key);
    return storedValue ? (JSON.parse(storedValue) as T) : null;
  } catch {
    return null;
  }
}

function writeStorage<T>(key: string, value: T) {
  if (typeof window === "undefined") {
    return;
  }

  window.localStorage.setItem(key, JSON.stringify(value));
}

function removeStorage(key: string) {
  if (typeof window === "undefined") {
    return;
  }

  window.localStorage.removeItem(key);
}

export function isDevModeEnabled() {
  const runtimeValue =
    typeof window !== "undefined"
      ? (window as Window & { __VIRIXA_DEV_MODE__?: string }).__VIRIXA_DEV_MODE__
      : undefined;
  const configuredValue = runtimeValue ?? process.env.NEXT_PUBLIC_DEV_MODE ?? process.env.VITE_DEV_MODE ?? "false";

  return process.env.NODE_ENV !== "production" && String(configuredValue).toLowerCase() === "true";
}

export function getDevPlanOptions(): DevPlanOption[] {
  return [
    {
      key: "starter",
      label: "Starter",
      description: "Internal test account for starter access",
      price: "$29/month",
    },
    {
      key: "growth",
      label: "Growth",
      description: "Internal test account for growth access",
      price: "$79/month",
    },
    {
      key: "scale",
      label: "Scale",
      description: "Internal test account for scale access",
      price: "$149/month",
    },
  ];
}

export function getPlanLabel(planKey: DevPlanKey | string | null | undefined) {
  const normalized = String(planKey ?? "starter").toLowerCase();

  if (normalized === "growth") {
    return "Growth";
  }

  if (normalized === "scale") {
    return "Scale";
  }

  return "Starter";
}

export function getSelectedPlanKey() {
  return (readStorage<DevPlanKey>(STORAGE_KEYS.selectedPlan) ?? "starter") as DevPlanKey;
}

export function setSelectedPlanKey(planKey: DevPlanKey) {
  writeStorage(STORAGE_KEYS.selectedPlan, planKey);
}

export function seedDevUsers() {
  // DEV-ONLY: this seeding is intentionally local-only for testing and should be removed before production.
  if (!isDevModeEnabled()) {
    return [] as DevUser[];
  }

  const existingUsers = readStorage<DevUser[]>(STORAGE_KEYS.users);
  if (existingUsers && existingUsers.length > 0) {
    return existingUsers;
  }

  const createdUsers = seededUsers.map((user, index) => ({
    id: `dev-${index + 1}`,
    createdAt: new Date().toISOString(),
    ...user,
  }));

  writeStorage(STORAGE_KEYS.users, createdUsers);
  return createdUsers;
}

export function getDevUsers() {
  const seeded = seedDevUsers();
  return seeded.length > 0 ? seeded : (readStorage<DevUser[]>(STORAGE_KEYS.users) ?? []);
}

export function signUpDevUser(input: { name: string; email: string; password: string; planKey: DevPlanKey }) {
  // DEV-ONLY: this bypasses payment and marks the account as active for local testing only.
  if (!isDevModeEnabled()) {
    return { ok: false as const, message: "Developer mode is disabled." };
  }

  const normalizedEmail = input.email.trim().toLowerCase();
  const users = getDevUsers();
  const duplicate = users.some((user) => user.email.toLowerCase() === normalizedEmail);

  if (duplicate) {
    return { ok: false as const, message: "That developer test email already exists." };
  }

  const user: DevUser = {
    id: `dev-${Date.now()}`,
    name: input.name.trim(),
    email: normalizedEmail,
    password: input.password,
    planKey: input.planKey,
    subscriptionActive: true,
    createdAt: new Date().toISOString(),
  };

  users.push(user);
  writeStorage(STORAGE_KEYS.users, users);
  writeStorage(STORAGE_KEYS.session, user);
  writeStorage(STORAGE_KEYS.selectedPlan, user.planKey);

  return { ok: true as const, user };
}

export function signInDevUser(email: string, password: string) {
  // DEV-ONLY: this mock login flow should be disabled before production.
  if (!isDevModeEnabled()) {
    return { ok: false as const, message: "Developer mode is disabled." };
  }

  const normalizedEmail = email.trim().toLowerCase();
  const users = getDevUsers();
  const user = users.find((entry) => entry.email.toLowerCase() === normalizedEmail);

  if (!user || user.password !== password) {
    return { ok: false as const, message: "Invalid developer test account credentials." };
  }

  writeStorage(STORAGE_KEYS.session, user);
  writeStorage(STORAGE_KEYS.selectedPlan, user.planKey);

  return { ok: true as const, user };
}

export function getStoredDevUser() {
  return readStorage<DevUser>(STORAGE_KEYS.session);
}

export function clearDevSession() {
  removeStorage(STORAGE_KEYS.session);
}
