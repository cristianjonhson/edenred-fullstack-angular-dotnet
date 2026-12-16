import { CommonModule } from "@angular/common";
import { Component, inject } from "@angular/core";
import { Router } from "@angular/router";
import { AuthService } from "../../core/auth.service";

@Component({
  standalone: true,
  imports: [CommonModule],
  template: `
    <section class="auth-card panel">
      <span class="eyebrow">ACCESO LOCAL DE DESARROLLO</span>
      <h2>Entra al centro de soporte</h2>
      <p class="muted">
        Selecciona un perfil sintético. El emisor local solo está disponible en
        Development/Test.
      </p>
      <p class="notice error" *ngIf="error">No fue posible iniciar sesión.</p>
      <div class="auth-options">
        <button
          class="button primary"
          (click)="login('agent')"
          [disabled]="loading"
        >
          Agente
        </button>
        <button
          class="button secondary"
          (click)="login('supervisor')"
          [disabled]="loading"
        >
          Supervisor
        </button>
      </div>
    </section>
  `,
})
export class LoginComponent {
  private auth = inject(AuthService);
  private router = inject(Router);
  loading = false;
  error = false;

  login(profile: "agent" | "supervisor") {
    this.loading = true;
    this.error = false;
    this.auth.login(profile).subscribe({
      next: () => void this.router.navigateByUrl("/"),
      error: () => {
        this.loading = false;
        this.error = true;
      },
    });
  }
}
