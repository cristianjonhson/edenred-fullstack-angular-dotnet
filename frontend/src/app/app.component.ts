import { CommonModule } from "@angular/common";
import { Component, inject } from "@angular/core";
import { RouterOutlet } from "@angular/router";
import { AuthService } from "./core/auth.service";
@Component({
  selector: "app-root",
  standalone: true,
  imports: [CommonModule, RouterOutlet],
  template: `
    <header>
      <div class="shell app-bar">
        <div>
          <span class="eyebrow">OPERATIONS DESK</span>
          <h1>Tickets de soporte</h1>
        </div>
        <div class="session-tools" *ngIf="auth.currentUser() as user">
          <div class="session-info">
            <strong>{{ user.name }}</strong>
            <span>Rol: {{ user.role }}</span>
          </div>
          <button class="button header-button" (click)="auth.logout()">
            Salir
          </button>
        </div>
      </div>
    </header>
    <main class="shell"><router-outlet /></main>
  `,
})
export class AppComponent {
  auth = inject(AuthService);
}
