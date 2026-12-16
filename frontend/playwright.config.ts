import { defineConfig, devices } from "@playwright/test";

const apiPort = 5059;
const frontendPort = 4300;
const signingKey = "e2e-only-signing-key-32-characters-minimum";

export default defineConfig({
  testDir: "./e2e",
  fullyParallel: false,
  retries: 0,
  reporter: [["list"], ["html", { open: "never" }]],
  use: {
    baseURL: `http://127.0.0.1:${frontendPort}`,
    trace: "retain-on-failure",
    screenshot: "only-on-failure",
  },
  projects: [{ name: "chromium", use: { ...devices["Desktop Chrome"] } }],
  webServer: [
    {
      command: `ASPNETCORE_ENVIRONMENT=Development Auth__SigningKey=${signingKey} Auth__DevelopmentIssuerEnabled=true Auth__DevelopmentUsers__agent__Subject=dev-agent Auth__DevelopmentUsers__agent__Email=agent@example.test Auth__DevelopmentUsers__agent__DisplayName=Development-Agent Auth__DevelopmentUsers__agent__Role=Agent Auth__DevelopmentUsers__supervisor__Subject=dev-supervisor Auth__DevelopmentUsers__supervisor__Email=supervisor@example.test Auth__DevelopmentUsers__supervisor__DisplayName=Development-Supervisor Auth__DevelopmentUsers__supervisor__Role=Supervisor Database__Provider=Sqlite Database__InitializeSchema=true ConnectionStrings__Tickets=\"Data Source=/tmp/support-tickets-e2e.db\" Cors__Origins__0=http://127.0.0.1:${frontendPort} dotnet run --project ../backend/src/SupportTickets.Api --urls http://127.0.0.1:${apiPort}`,
      url: `http://127.0.0.1:${apiPort}/swagger/index.html`,
      reuseExistingServer: false,
      timeout: 120_000,
    },
    {
      command: `npm start -- --host 127.0.0.1 --port ${frontendPort}`,
      url: `http://127.0.0.1:${frontendPort}/login`,
      reuseExistingServer: false,
      timeout: 120_000,
    },
  ],
});
