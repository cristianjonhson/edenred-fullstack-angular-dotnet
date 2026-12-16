import { Component, inject } from "@angular/core";
import { CommonModule } from "@angular/common";
import { FormBuilder, ReactiveFormsModule, Validators } from "@angular/forms";
import { RouterLink } from "@angular/router";
import { finalize } from "rxjs";
import {
  DEFAULT_TICKET_PRIORITY,
  Page,
  Priority,
  TICKET_FIELD_LIMITS,
  TICKET_PRIORITIES,
  TICKET_STATUSES,
  Ticket,
  TicketStatus,
} from "../../core/models";
import { TicketsService } from "../../core/tickets.service";
import { LoadingIndicatorComponent } from "../../shared/components/loading-indicator/loading-indicator.component";
import { trimmedLength } from "../../shared/validators/trimmed-length.validator";

const MIN_LOADING_MS = 250;

@Component({
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink, LoadingIndicatorComponent],
  templateUrl: "./ticket-list.component.html",
})
export class TicketListComponent {
  private api = inject(TicketsService);
  private fb = inject(FormBuilder);
  filters = this.fb.nonNullable.group({ q: "", status: "", priority: "" });
  form = this.fb.nonNullable.group({
    title: [
      "",
      [
        Validators.required,
        trimmedLength(TICKET_FIELD_LIMITS.titleMinLength, TICKET_FIELD_LIMITS.titleMaxLength),
      ],
    ],
    description: [
      "",
      [
        Validators.required,
        trimmedLength(
          TICKET_FIELD_LIMITS.descriptionMinLength,
          TICKET_FIELD_LIMITS.descriptionMaxLength,
        ),
      ],
    ],
    priority: [DEFAULT_TICKET_PRIORITY as Priority],
  });
  data: Page<Ticket> | null = null;
  loading = false;
  listError = "";
  formError = "";
  success = "";
  get totalPages() {
    return this.data ? Math.ceil(this.data.totalItems / this.data.pageSize) : 0;
  }
  statuses: readonly TicketStatus[] = TICKET_STATUSES;
  priorities: readonly Priority[] = TICKET_PRIORITIES;
  constructor() {
    this.load();
  }
  load(page = 1) {
    const startedAt = Date.now();
    this.loading = true;
    this.listError = "";
    this.data = null;
    this.api
      .list({ ...this.filters.getRawValue(), page, pageSize: 8 })
      .pipe(finalize(() => (this.loading = false)))
      .subscribe({
        next: (x) => {
          this.data = x;
          this.finishLoading(startedAt);
        },
        error: (e) => {
          this.listError = this.listMessage(e);
          this.finishLoading(startedAt);
        },
      });
  }
  private finishLoading(startedAt: number) {
    const remaining = Math.max(0, MIN_LOADING_MS - (Date.now() - startedAt));
    setTimeout(() => (this.loading = false), remaining);
  }
  create() {
    this.success = "";
    this.formError = "";
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.api.create(this.form.getRawValue()).subscribe({
      next: () => {
        this.success = "Ticket creado correctamente.";
        this.form.reset({ priority: DEFAULT_TICKET_PRIORITY });
        this.load();
      },
      error: (e) => (this.formError = this.message(e)),
    });
  }
  listMessage(e: any) {
    if (e.status === 0)
      return "No se pudo conectar con el servicio de tickets. Verifica que esté disponible e inténtalo nuevamente.";
    if (e.status >= 500)
      return "El servicio de tickets encontró un error interno (HTTP 500). Inténtalo nuevamente más tarde.";
    return this.message(e);
  }
  message(e: any) {
    return e.status === 400
      ? "Revisa los datos ingresados."
      : e.status === 404
        ? "El recurso no existe."
        : "No se pudo completar la operación. Intenta nuevamente.";
  }
}
