import { expect, test } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.addInitScript((apiUrl) => {
    (
      window as typeof window & { __SUPPORT_TICKETS_API_URL__?: string }
    ).__SUPPORT_TICKETS_API_URL__ = apiUrl;
  }, "http://127.0.0.1:5059");
});

test("agent can list, filter, create and comment on a ticket", async ({
  page,
}) => {
  const title = `E2E synthetic ticket ${Date.now()}`;
  await page.goto("/login");
  await page.getByRole("button", { name: "Agente" }).click();
  await expect(
    page.getByRole("heading", { name: "Trabajo visible, resolución rápida." }),
  ).toBeVisible();
  await expect(page.getByText("Development-Agent")).toBeVisible();
  await expect(page.getByText("Rol: Agent")).toBeVisible();

  await page.getByLabel("Buscar").fill("Printer");
  await page.getByRole("button", { name: "Filtrar" }).click();
  await expect(page.getByText("Printer not working")).toBeVisible();
  await page.screenshot({
    path: "docs/ui-screenshots/ticket-list-desktop.png",
    fullPage: true,
  });

  await page.getByLabel("Título").fill(title);
  await page
    .getByLabel("Descripción")
    .fill("A synthetic ticket created by the end-to-end test.");
  await page.getByRole("button", { name: "Crear ticket" }).click();
  await expect(page.getByText("Ticket creado correctamente.")).toBeVisible();

  await page.getByLabel("Buscar").fill("");
  await page.getByRole("button", { name: "Filtrar" }).click();
  await page.getByText(title, { exact: true }).click();
  await expect(page.getByRole("heading", { name: title })).toBeVisible();
  await page
    .getByLabel("Agregar comentario")
    .fill("E2E comment from the agent.");
  await page.getByRole("button", { name: "Publicar comentario" }).click();
  await expect(page.getByText("E2E comment from the agent.")).toBeVisible();
  await page.screenshot({
    path: "docs/ui-screenshots/ticket-detail-desktop.png",
    fullPage: true,
  });
});

test("agent cannot change status and receives a backend 403", async ({
  page,
}) => {
  await page.goto("/login");
  const tokenResponse = page.waitForResponse(
    (response) =>
      response.url().endsWith("/api/auth/development-token") &&
      response.request().method() === "POST",
  );
  await page.getByRole("button", { name: "Agente" }).click();
  const token = (await (await tokenResponse).json()).accessToken as string;
  await page
    .getByRole("link")
    .filter({ hasText: "Printer not working" })
    .click();
  await expect(
    page.getByText("Solo un supervisor puede cambiar el estado."),
  ).toBeVisible();

  const result = await page.evaluate(async (token) => {
    const tickets = await fetch(
      "http://127.0.0.1:5059/api/tickets?page=1&pageSize=1",
      {
        headers: { Authorization: `Bearer ${token}` },
      },
    ).then((response) => response.json());
    return fetch(
      `http://127.0.0.1:5059/api/tickets/${tickets.items[0].id}/status`,
      {
        method: "PATCH",
        headers: {
          "Content-Type": "application/json",
          Authorization: `Bearer ${token}`,
        },
        body: JSON.stringify({ status: "InProgress" }),
      },
    ).then((response) => response.status);
  }, token);
  expect(result).toBe(403);
  await page.setViewportSize({ width: 390, height: 844 });
  await page.screenshot({
    path: "docs/ui-screenshots/ticket-forbidden-mobile.png",
    fullPage: true,
  });
});

test("supervisor sees the session role, status controls and can log out", async ({
  page,
}) => {
  await page.goto("/login");
  await page.getByRole("button", { name: "Supervisor" }).click();

  await expect(
    page.getByRole("heading", { name: "Trabajo visible, resolución rápida." }),
  ).toBeVisible();
  await expect(page.getByText("Development-Supervisor")).toBeVisible();
  await expect(page.getByText("Rol: Supervisor")).toBeVisible();

  await page
    .getByRole("link")
    .filter({ hasText: "Printer not working" })
    .click();
  await expect(page.locator(".steps button")).toHaveCount(4);
  await expect(
    page.getByText("Solo un supervisor puede cambiar el estado."),
  ).not.toBeVisible();

  await page.getByRole("button", { name: "Salir" }).click();
  await expect(page).toHaveURL(/\/login$/);
});
