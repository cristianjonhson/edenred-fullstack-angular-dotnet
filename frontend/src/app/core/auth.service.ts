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
  role: UserRole;
  exp: number;
}

@Injectable({ providedIn: "root" })
export class AuthService {
  private http = inject(HttpClient);
  private router = inject(Router);
  private accessToken: string | null = null;

  login(profile: "agent" | "supervisor") {
    return this.http
      .post<TokenResponse>(`${environment.apiUrl}/api/auth/development-token`, { profile })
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
      const claims = JSON.parse(atob(payload)) as TokenClaims;
      return claims.exp * 1000 > Date.now() ? claims : null;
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
}
