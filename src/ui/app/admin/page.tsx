import { AdminDesk } from "./admin-desk";

export const dynamic = "force-dynamic";

export default function AdminPage() {
  return (
    <div className="admin">
      <header className="admin-bar">
        <img className="mark" src="/carbonit-mark.png" alt="CarbonIT" width={429} height={359} />
      </header>
      <main className="wide">
        <h1>Yönetim</h1>
        <p className="lead">Dönem raporu, teşvik kartı ve model anahtarı.</p>
        <AdminDesk />
      </main>
    </div>
  );
}
