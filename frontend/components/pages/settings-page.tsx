import { AppShell } from "../layout/app-shell";

const sections = [
  { title: "Profile", description: "Update your team and brand preferences." },
  { title: "Password", description: "Manage your account credentials securely." },
  { title: "Notifications", description: "Choose how you receive updates and alerts." },
  { title: "Connected Accounts", description: "Connect your publishing platforms." },
];

export function SettingsPage() {
  return (
    <AppShell title="Settings">
      <div className="grid gap-6 lg:grid-cols-2">
        {sections.map((section) => (
          <div key={section.title} className="rounded-[2rem] border border-slate-200 bg-white p-6 shadow-sm">
            <h2 className="text-xl font-semibold text-slate-900">{section.title}</h2>
            <p className="mt-2 text-sm leading-7 text-slate-600">{section.description}</p>
            <div className="mt-5 flex flex-wrap gap-3">
              {section.title === "Connected Accounts" ? (
                ["TikTok", "YouTube", "Instagram", "Facebook"].map((platform) => (
                  <button key={platform} className="rounded-full border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 transition hover:border-sky-400 hover:text-sky-700">
                    Connect {platform}
                  </button>
                ))
              ) : (
                <button className="rounded-full bg-sky-600 px-4 py-2 text-sm font-semibold text-white transition hover:bg-sky-700">
                  Update
                </button>
              )}
            </div>
          </div>
        ))}
      </div>
    </AppShell>
  );
}
