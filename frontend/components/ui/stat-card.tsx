export function StatCard({
  label,
  value,
  accent = "sky",
}: {
  label: string;
  value: string;
  accent?: "sky" | "violet";
}) {
  const accentClasses =
    accent === "sky"
      ? "border-sky-200 bg-sky-50 text-sky-700"
      : "border-violet-200 bg-violet-50 text-violet-700";

  return (
    <div className={`rounded-2xl border p-5 ${accentClasses}`}>
      <p className="text-sm font-medium">{label}</p>
      <p className="mt-2 text-2xl font-semibold">{value}</p>
    </div>
  );
}
