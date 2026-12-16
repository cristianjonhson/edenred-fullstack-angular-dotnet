import { Injectable, inject } from "@angular/core";
import { HttpClient } from "@angular/common/http";
import { Router } from "@angular/router";
import { tap } from "rxjs";
import { environment } from "../../environments/environment";

export type UserRole = "Agent" | "Supervisor";

interface TokenResponse {
  accessToken: string;
  tokenType: string;
  expiresIn: number;
}

interface TokenClaims {
  sub: string;
  email: string;
  name: string;
  role?: UserRole;
  "http://schemas.microsoft.com/ws/2008/06/identity/claims/role"?: UserRole;
  exp: number;
}

export interface CurrentUser {
  name: string;
  role: UserRole;
}

const roleClaim =
  "http://schemas.microsoft.com/ws/2008/06/identity/claims/role";

@Injectable({ providedIn: "root" })
export class AuthService {
  private http = inject(HttpClient);
  private router = inject(Router);
  private accessToken: string | null = null;

  login(profile: "agent" | "supervisor") {
    return this.http
      .post<TokenResponse>(`${environment.apiUrl}/api/auth/development-token`, {
        profile,
      })
      .pipe(tap((response) => (this.accessToken = response.accessToken)));
  }

  logout() {
    this.accessToken = null;
    void this.router.navigateByUrl("/login");
  }

  token() {
    return this.accessToken;
  }

  claims(): TokenClaims | null {
    const token = this.token();
    if (!token) return null;
    try {
      const payload = token.split(".")[1];
      const normalized = payload.replace(/-/g, "+").replace(/_/g, "/");
      const padded = normalized.padEnd(
        Math.ceil(normalized.length / 4) * 4,
        "=",
      );
      const claims = JSON.parse(atob(padded)) as TokenClaims;
      const role = claims.role ?? claims[roleClaim];
      if (!role || !["Agent", "Supervisor"].includes(role)) return null;
      return claims.exp * 1000 > Date.now() ? { ...claims, role } : null;
    } catch {
      return null;
    }
  }

  isAuthenticated() {
    return this.claims() !== null;
  }

  isSupervisor() {
    return this.claims()?.role === "Supervisor";
  }

  currentUser(): CurrentUser | null {
    const claims = this.claims();
    return claims ? { name: claims.name, role: claims.role! } : null;
  }
}
