import { Link } from "react-router-dom";
import { AppShell } from "../layout/app-shell";

const projects = [
  {
    name: "AI Growth Shorts",
    niche: "AI",
    status: "Active",
    videosGenerated: 24,
    lastRun: "2h ago",
  },
  {
    name: "Finance Pulse",
    niche: "Finance",
    status: "Draft",
    videosGenerated: 10,
    lastRun: "Yesterday",
  },
  {
    name: "Motivation Loop",
    niche: "Motivation",
    status: "Paused",
    videosGenerated: 8,
    lastRun: "3d ago",
  },
];

export function ProjectsPage() {
  return (
    <AppShell title="Projects">
      <div className="rounded-[2rem] border border-slate-200 bg-white p-6 shadow-sm">
        <div className="mb-6 flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <h2 className="text-xl font-semibold text-slate-900">Active Projects</h2>
            <p className="mt-1 text-sm text-slate-600">Manage your content pipelines and publishing history.</p>
          </div>
          <Link to="/new-project" className="rounded-full bg-sky-600 px-4 py-2 text-sm font-semibold text-white transition hover:bg-sky-700">
            New Project
          </Link>
        </div>

        <div className="overflow-x-auto">
          <table className="min-w-full text-left text-sm">
            <thead className="border-b border-slate-200 text-slate-600">
              <tr>
                <th className="py-3 pr-4 font-medium">Project Name</th>
                <th className="py-3 pr-4 font-medium">Niche</th>
                <th className="py-3 pr-4 font-medium">Status</th>
                <th className="py-3 pr-4 font-medium">Videos Generated</th>
                <th className="py-3 pr-4 font-medium">Last Run</th>
                <th className="py-3 pr-4 font-medium">Actions</th>
              </tr>
            </thead>
            <tbody>
              {projects.map((project) => (
                <tr key={project.name} className="border-b border-slate-100 text-slate-700">
                  <td className="py-3 pr-4 font-medium text-slate-900">{project.name}</td>
                  <td className="py-3 pr-4">{project.niche}</td>
                  <td className="py-3 pr-4">{project.status}</td>
                  <td className="py-3 pr-4">{project.videosGenerated}</td>
                  <td className="py-3 pr-4">{project.lastRun}</td>
                  <td className="py-3 pr-4">
                    <button className="rounded-full border border-slate-300 px-3 py-1.5 text-sm font-medium text-slate-700 transition hover:border-sky-400 hover:text-sky-700">
                      View
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </AppShell>
  );
}
