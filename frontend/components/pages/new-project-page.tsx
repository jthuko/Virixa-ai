import { useState } from "react";
import { Link } from "react-router-dom";
import { AppShell } from "../layout/app-shell";

const niches = ["AI", "Finance", "Motivation", "Health", "History", "Technology", "Custom"];
const platformOptions = ["TikTok", "YouTube Shorts", "Instagram Reels", "Facebook Reels"];
const scheduleOptions = ["Daily", "Twice Daily", "Three Times Daily"];

export function NewProjectPage() {
  const [step, setStep] = useState(1);
  const [selectedNiche, setSelectedNiche] = useState("AI");
  const [selectedPlatforms, setSelectedPlatforms] = useState<string[]>(["TikTok"]);
  const [selectedSchedule, setSelectedSchedule] = useState("Daily");

  const togglePlatform = (platform: string) => {
    setSelectedPlatforms((current) =>
      current.includes(platform) ? current.filter((item) => item !== platform) : [...current, platform],
    );
  };

  return (
    <AppShell title="New Project">
      <div className="rounded-[2rem] border border-slate-200 bg-white p-6 shadow-sm lg:p-8">
        <div className="mb-8 flex items-center gap-2 text-sm text-slate-500">
          {[1, 2, 3, 4].map((item) => (
            <div key={item} className={`rounded-full px-3 py-1 ${step >= item ? "bg-sky-600 text-white" : "bg-slate-100 text-slate-600"}`}>
              Step {item}
            </div>
          ))}
        </div>

        {step === 1 ? (
          <div className="space-y-6">
            <div>
              <h2 className="text-2xl font-semibold text-slate-900">Choose niche</h2>
              <p className="mt-2 text-slate-600">Select the niche that best fits the content direction of this project.</p>
            </div>
            <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
              {niches.map((niche) => (
                <button
                  key={niche}
                  type="button"
                  onClick={() => setSelectedNiche(niche)}
                  className={`rounded-2xl border px-4 py-3 text-left text-sm font-medium transition ${selectedNiche === niche ? "border-sky-500 bg-sky-50 text-sky-700" : "border-slate-200 text-slate-700 hover:border-sky-400"}`}
                >
                  {niche}
                </button>
              ))}
            </div>
          </div>
        ) : null}

        {step === 2 ? (
          <div className="space-y-6">
            <div>
              <h2 className="text-2xl font-semibold text-slate-900">Select platforms</h2>
              <p className="mt-2 text-slate-600">Choose where you want the content to be published.</p>
            </div>
            <div className="grid gap-3 sm:grid-cols-2">
              {platformOptions.map((platform) => (
                <label key={platform} className="flex items-center gap-3 rounded-2xl border border-slate-200 px-4 py-3 text-sm font-medium text-slate-700">
                  <input type="checkbox" checked={selectedPlatforms.includes(platform)} onChange={() => togglePlatform(platform)} className="h-4 w-4 rounded border-slate-300 text-sky-600 focus:ring-sky-500" />
                  {platform}
                </label>
              ))}
            </div>
          </div>
        ) : null}

        {step === 3 ? (
          <div className="space-y-6">
            <div>
              <h2 className="text-2xl font-semibold text-slate-900">Posting schedule</h2>
              <p className="mt-2 text-slate-600">Choose how frequently you want the system to publish.</p>
            </div>
            <div className="grid gap-3 sm:grid-cols-3">
              {scheduleOptions.map((option) => (
                <button
                  key={option}
                  type="button"
                  onClick={() => setSelectedSchedule(option)}
                  className={`rounded-2xl border px-4 py-3 text-sm font-medium transition ${selectedSchedule === option ? "border-sky-500 bg-sky-50 text-sky-700" : "border-slate-200 text-slate-700 hover:border-sky-400"}`}
                >
                  {option}
                </button>
              ))}
            </div>
          </div>
        ) : null}

        {step === 4 ? (
          <div className="space-y-6">
            <div>
              <h2 className="text-2xl font-semibold text-slate-900">Review</h2>
              <p className="mt-2 text-slate-600">Confirm your project choices before launching.</p>
            </div>
            <div className="rounded-3xl border border-slate-200 bg-slate-50 p-5">
              <p className="text-sm text-slate-500">Niche</p>
              <p className="mt-1 font-semibold text-slate-900">{selectedNiche}</p>
              <p className="mt-4 text-sm text-slate-500">Platforms</p>
              <p className="mt-1 font-semibold text-slate-900">{selectedPlatforms.join(", ")}</p>
              <p className="mt-4 text-sm text-slate-500">Schedule</p>
              <p className="mt-1 font-semibold text-slate-900">{selectedSchedule}</p>
            </div>
          </div>
        ) : null}

        <div className="mt-8 flex flex-col gap-3 sm:flex-row sm:justify-between">
          <div className="flex gap-3">
            {step > 1 ? (
              <button type="button" onClick={() => setStep((current) => current - 1)} className="rounded-full border border-slate-300 px-4 py-2 text-sm font-semibold text-slate-700 transition hover:border-sky-400 hover:text-sky-700">
                Back
              </button>
            ) : null}
            {step < 4 ? (
              <button type="button" onClick={() => setStep((current) => current + 1)} className="rounded-full bg-sky-600 px-4 py-2 text-sm font-semibold text-white transition hover:bg-sky-700">
                Continue
              </button>
            ) : (
              <button type="button" className="rounded-full bg-sky-600 px-4 py-2 text-sm font-semibold text-white transition hover:bg-sky-700">
                Launch Project
              </button>
            )}
          </div>
          <Link to="/projects" className="text-sm font-medium text-slate-600 transition hover:text-sky-700">
            Cancel
          </Link>
        </div>
      </div>
    </AppShell>
  );
}
