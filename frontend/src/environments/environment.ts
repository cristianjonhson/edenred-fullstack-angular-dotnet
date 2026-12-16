export const environment = {
  production: false,
  apiUrl:
    (globalThis as typeof globalThis & { __SUPPORT_TICKETS_API_URL__?: string })
      .__SUPPORT_TICKETS_API_URL__ ?? "http://localhost:5055",
};
