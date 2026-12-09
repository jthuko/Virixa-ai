import { Link } from "react-router-dom";

const solutions = [
  { name: "LeadOps", area: "Sales operations", description: "Capture, qualify, assign, and follow up with incoming leads.", status: "First release in development" },
  { name: "InvoiceOps", area: "Finance operations", description: "Streamline invoice processing, validation, and approval.", status: "Coming soon" },
  { name: "OnboardOps", area: "People operations", description: "Coordinate employee onboarding across your business systems.", status: "Coming soon" },
];

export function SolutionCards({ workspace = false }: { workspace?: boolean }) {
  const Heading = workspace ? "h2" : "h3";

  return (
    <div className="grid gap-5 md:grid-cols-3">
      {solutions.map((solution) => (
        <article key={solution.name} className="rounded-2xl border border-slate-200 bg-white p-6">
          <p className="text-sm font-semibold text-sky-700">{solution.area}</p>
          <Heading className="mt-2 text-2xl font-semibold">{solution.name}</Heading>
          <p className="mt-2 leading-7 text-slate-600">{solution.description}</p>
          <div className="mt-5 border-t border-slate-100 pt-4 text-sm font-medium text-slate-700">
            {workspace && solution.name === "LeadOps" ? (
              <Link to="/workflows" className="font-semibold text-sky-700 hover:underline">Open LeadOps workflows</Link>
            ) : solution.status}
          </div>
        </article>
      ))}
    </div>
  );
}
