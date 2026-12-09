import { useState } from "react";
import { Sidebar } from "./components/layout/Sidebar";
import { Dashboard } from "./components/dashboard/Dashboard";
import { AgentPage } from "./components/agent/AgentPage";
import { EmailsPage } from "./components/emails/EmailsPage";
import { PartnersPage } from "./components/partners/PartnersPage";
import UtilityTariffSettings from "./components/settings/UtilityTariffSettings";
import type { Page } from "./types";

function App() {
  const [page, setPage] = useState<Page>("dashboard");

  return (
    <div className="app">
      <Sidebar page={page} onNavigate={setPage} />

      <main className="main">
        <div className="main-inner">
          {page === "dashboard" && <Dashboard onNavigate={setPage} />}
          {page === "partners" && <PartnersPage />}
          {page === "emails" && <EmailsPage />}
          {page === "agent" && <AgentPage />}
          {page === "settings" && <UtilityTariffSettings />}
        </div>
      </main>
    </div>
  );
}

export default App;
