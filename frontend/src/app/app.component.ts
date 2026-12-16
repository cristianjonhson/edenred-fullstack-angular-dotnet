import { CommonModule } from "@angular/common";
import { Component, inject } from "@angular/core";
import { RouterOutlet } from "@angular/router";
import { AuthService } from "./core/auth.service";
@Component({
  selector: "app-root",
  standalone: true,
  imports: [CommonModule, RouterOutlet],
  template:
    '<header><div class="shell app-bar"><div><span class="eyebrow">OPERATIONS DESK</span><h1>Tickets de soporte</h1></div><button *ngIf="auth.isAuthenticated()" class="button header-button" (click)="auth.logout()">Salir</button></div></header><main class="shell"><router-outlet /></main>',
})
export class AppComponent {
  auth = inject(AuthService);
}
