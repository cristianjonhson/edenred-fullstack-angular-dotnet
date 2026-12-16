import { Component } from "@angular/core";
import { RouterLink } from "@angular/router";

@Component({
  standalone: true,
  imports: [RouterLink],
  template: `
    <section class="auth-card panel">
      <span class="eyebrow">403 · ACCESO DENEGADO</span>
      <h2>Este perfil no tiene ese permiso.</h2>
      <p class="muted">
        La API rechazó la operación y no se modificó ningún dato.
      </p>
      <a class="button secondary" routerLink="/">Volver al listado</a>
    </section>
  `,
})
export class ForbiddenComponent {}
