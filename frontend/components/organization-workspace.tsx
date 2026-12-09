import { LeadOpsWorkspace, OrganizationProfile, type LeadOpsView } from "./leadops-workspace";
import { OrganizationUsage } from "./organization-usage";
import { OrganizationMembers } from "./organization-members";
import { useEffect, useState, type FormEvent } from "react";
import { apiRequest, authenticatedMutation } from "../lib/auth";

type Organization = { id: string; name: string; role: string };

export function OrganizationWorkspace({ showMembers, showUsage, leadOpsView }: { showMembers: boolean; showUsage: boolean; leadOpsView?: LeadOpsView }) {
  const [organizations, setOrganizations] = useState<Organization[] | null>(null);
  const [selected, setSelected] = useState("");
  const [creating, setCreating] = useState(false);
  const [loadFailed, setLoadFailed] = useState(false);
  const [createFailed, setCreateFailed] = useState(false);

  useEffect(() => {
    const abort = new AbortController();
    void apiRequest("/api/organizations", { signal: abort.signal })
      .then(async response => {
        if (!response.ok) throw new Error();
        const list: Organization[] = await response.json();
        if (abort.signal.aborted) return;
        const previous = sessionStorage.getItem("virixa-organization");
        setOrganizations(list);
        setSelected(list.find(item => item.id === previous)?.id ?? list[0]?.id ?? "");
      })
      .catch(() => {
        if (!abort.signal.aborted) setLoadFailed(true);
      });
    return () => abort.abort();
  }, []);

  function select(id: string) {
    setSelected(id);
    sessionStorage.setItem("virixa-organization", id);
  }

  async function create(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const name = String(new FormData(form).get("name")).trim();
    if (!name) return;
    setCreating(true);
    setCreateFailed(false);
    try {
      const response = await authenticatedMutation("/api/organizations", { name });
      if (!response.ok) throw new Error();
      const organization: Organization = await response.json();
      setOrganizations(list => [...(list ?? []), organization]);
      select(organization.id);
      form.reset();
    } catch {
      setCreateFailed(true);
    } finally {
      setCreating(false);
    }
  }

  if (loadFailed) return <p role="alert">Organizations could not be loaded.</p>;
  if (!organizations) return <p role="status">Loading organizations…</p>;

  const activeOrganization = organizations.find(item => item.id === selected);

  return (
    <>
      {organizations.length > 0 && (
        <label className="mb-4 block text-sm font-medium">Organization
          <select value={selected} onChange={event => select(event.target.value)}
            className="ml-3 rounded-lg border border-slate-300 bg-white px-3 py-2">
            {organizations.map(item => <option key={item.id} value={item.id}>{item.name} ({item.role})</option>)}
          </select>
        </label>
      )}
      <form onSubmit={create} className="mb-6 flex flex-wrap items-end gap-3">
        <label className="text-sm font-medium">New organization name
          <input name="name" required maxLength={200}
            className="mt-1 block rounded-lg border border-slate-300 bg-white px-3 py-2" />
        </label>
        <button type="submit" disabled={creating} className="rounded-lg bg-sky-700 px-4 py-2 text-sm font-semibold text-white disabled:opacity-60">
          {creating ? "Creating…" : "Create organization"}
        </button>
        {createFailed && <p role="alert" className="text-sm text-red-700">Organization creation failed.</p>}
      </form>
      {activeOrganization && showMembers
        ? <div key={selected}>
            <OrganizationProfile id={selected} canManage={["Owner", "Administrator"].includes(activeOrganization.role)}
              onNameChange={name => setOrganizations(list => list?.map(item => item.id === selected ? { ...item, name } : item) ?? null)} />
            {["Owner", "Administrator"].includes(activeOrganization.role) &&
              <OrganizationMembers id={selected} role={activeOrganization.role} />}
          </div>
        : activeOrganization && showUsage
          ? <OrganizationUsage key={selected} id={selected} />
          : activeOrganization && leadOpsView
            ? <LeadOpsWorkspace key={selected + leadOpsView} id={selected} role={activeOrganization.role} view={leadOpsView} />
            : null}
    </>
  );
}
