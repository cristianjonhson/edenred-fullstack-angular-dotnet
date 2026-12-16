import { TestBed } from "@angular/core/testing";
import {
  HttpClient,
  provideHttpClient,
  withInterceptors,
} from "@angular/common/http";
import {
  HttpTestingController,
  provideHttpClientTesting,
} from "@angular/common/http/testing";
import { provideRouter, Router } from "@angular/router";
import { AuthService } from "./auth.service";
import { authInterceptor } from "./auth.interceptor";

describe("authInterceptor", () => {
  let http: HttpClient;
  let controller: HttpTestingController;
  let auth: AuthService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        provideRouter([]),
      ],
    });
    http = TestBed.inject(HttpClient);
    controller = TestBed.inject(HttpTestingController);
    auth = TestBed.inject(AuthService);
  });

  afterEach(() => {
    controller.verify();
  });

  function authenticate() {
    auth.login("agent").subscribe();
    controller
      .expectOne((request) =>
        request.url.endsWith("/api/auth/development-token"),
      )
      .flush({
        accessToken: "test-token",
        tokenType: "Bearer",
        expiresIn: 3600,
      });
  }

  it("adds the validated session token as Bearer", () => {
    authenticate();
    http.get("/api/tickets").subscribe();

    const request = controller.expectOne("/api/tickets");
    expect(request.request.headers.get("Authorization")).toBe(
      "Bearer test-token",
    );
    request.flush({});
  });

  it("clears the session after a 401", () => {
    authenticate();
    http.get("/api/tickets").subscribe({ error: () => undefined });

    controller
      .expectOne("/api/tickets")
      .flush({}, { status: 401, statusText: "Unauthorized" });

    expect(auth.token()).toBeNull();
  });

  it("navigates to forbidden after a 403", async () => {
    const router = TestBed.inject(Router);
    spyOn(router, "navigateByUrl").and.returnValue(Promise.resolve(true));
    http.get("/api/tickets").subscribe({ error: () => undefined });

    controller
      .expectOne("/api/tickets")
      .flush({}, { status: 403, statusText: "Forbidden" });
    await Promise.resolve();

    expect(router.navigateByUrl).toHaveBeenCalledWith("/forbidden");
  });

  it("passes status changes to the backend, which remains authoritative", () => {
    authenticate();
    http
      .patch("/api/tickets/ticket-1/status", { status: "InProgress" })
      .subscribe({
        error: () => undefined,
      });

    const request = controller.expectOne("/api/tickets/ticket-1/status");
    expect(request.request.method).toBe("PATCH");
    request.flush({}, { status: 403, statusText: "Forbidden" });
  });
});
