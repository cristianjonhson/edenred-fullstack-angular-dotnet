import { TestBed } from "@angular/core/testing";
import { provideHttpClient } from "@angular/common/http";
import {
  HttpTestingController,
  provideHttpClientTesting,
} from "@angular/common/http/testing";
import { provideRouter, Router } from "@angular/router";
import { AuthService } from "./auth.service";

const roleClaim =
  "http://schemas.microsoft.com/ws/2008/06/identity/claims/role";

function token(role: "Agent" | "Supervisor") {
  const encode = (value: unknown) => btoa(JSON.stringify(value));
  return `${encode({ alg: "none", typ: "JWT" })}.${encode({
    sub: `dev-${role.toLowerCase()}`,
    email: `${role.toLowerCase()}@example.test`,
    name: `Development ${role}`,
    [roleClaim]: role,
    exp: Math.floor(Date.now() / 1000) + 3600,
  })}.signature`;
}

describe("AuthService", () => {
  let auth: AuthService;
  let controller: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
      ],
    });
    auth = TestBed.inject(AuthService);
    controller = TestBed.inject(HttpTestingController);
  });

  afterEach(() => controller.verify());

  it("stores Supervisor name and normalized role after selecting the profile", () => {
    auth.login("supervisor").subscribe();
    const request = controller.expectOne((item) =>
      item.url.endsWith("/api/auth/development-token"),
    );

    expect(request.request.body).toEqual({ profile: "supervisor" });
    request.flush({
      accessToken: token("Supervisor"),
      tokenType: "Bearer",
      expiresIn: 3600,
    });

    expect(auth.currentUser()).toEqual({
      name: "Development Supervisor",
      role: "Supervisor",
    });
    expect(auth.isSupervisor()).toBeTrue();
  });

  it("stores Agent name and role without granting supervisor access", () => {
    auth.login("agent").subscribe();
    controller
      .expectOne((item) => item.url.endsWith("/api/auth/development-token"))
      .flush({
        accessToken: token("Agent"),
        tokenType: "Bearer",
        expiresIn: 3600,
      });

    expect(auth.currentUser()).toEqual({
      name: "Development Agent",
      role: "Agent",
    });
    expect(auth.isSupervisor()).toBeFalse();
  });

  it("clears the current session on logout", () => {
    spyOn(TestBed.inject(Router), "navigateByUrl").and.returnValue(
      Promise.resolve(true),
    );
    auth.login("agent").subscribe();
    controller
      .expectOne((item) => item.url.endsWith("/api/auth/development-token"))
      .flush({
        accessToken: token("Agent"),
        tokenType: "Bearer",
        expiresIn: 3600,
      });

    auth.logout();

    expect(auth.currentUser()).toBeNull();
    expect(auth.token()).toBeNull();
  });
});
