import { Component, Input } from "@angular/core";

@Component({
  selector: "app-loading-indicator",
  standalone: true,
  template: `
    <div class="loading-indicator" role="status" aria-live="polite">
      <span class="loading-indicator__spinner" aria-hidden="true"></span>
      <span>{{ label }}</span>
    </div>
  `,
})
export class LoadingIndicatorComponent {
  @Input() label = "Cargando...";
}
