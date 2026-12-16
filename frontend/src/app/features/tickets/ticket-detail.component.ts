import { Component, inject } from "@angular/core";
import { CommonModule } from "@angular/common";
import { ActivatedRoute, RouterLink } from "@angular/router";
import { FormBuilder, ReactiveFormsModule, Validators } from "@angular/forms";
import { forkJoin } from "rxjs";
import {
  Comment,
  TICKET_FIELD_LIMITS,
  TICKET_STATUSES,
  Ticket,
  TicketStatus,
} from "../../core/models";
import { TicketsService } from "../../core/tickets.service";
import { AuthService } from "../../core/auth.service";
import { LoadingIndicatorComponent } from "../../shared/components/loading-indicator/loading-indicator.component";
import { trimmedLength } from "../../shared/validators/trimmed-length.validator";

const MIN_LOADING_MS = 250;

@Component({
  standalone: true,
  imports: [CommonModule, RouterLink, ReactiveFormsModule, LoadingIndicatorComponent],
  templateUrl: "./ticket-detail.component.html",
})
export class TicketDetailComponent {
  private api = inject(TicketsService);
  auth = inject(AuthService);
  private route = inject(ActivatedRoute);
  private fb = inject(FormBuilder);
  id = this.route.snapshot.paramMap.get("id")!;
  ticket?: Ticket;
  comments: Comment[] = [];
  error = "";
  commentForm = this.fb.nonNullable.group({
    text: [
      "",
      [
        Validators.required,
        trimmedLength(
          TICKET_FIELD_LIMITS.commentMinLength,
          TICKET_FIELD_LIMITS.commentMaxLength,
        ),
      ],
    ],
  });
  statuses: readonly TicketStatus[] = TICKET_STATUSES;
  loading = true;
  constructor() {
    const startedAt = Date.now();
    forkJoin({
      ticket: this.api.get(this.id),
      comments: this.api.comments(this.id),
    }).subscribe({
      next: (x) => {
        this.ticket = x.ticket;
        this.comments = x.comments;
        this.finishLoading(startedAt);
      },
      error: (e) => {
        this.error =
          e.status === 404
            ? "Ticket no encontrado."
            : "No se pudo cargar el ticket.";
        this.finishLoading(startedAt);
      },
    });
  }
  private finishLoading(startedAt: number) {
    const remaining = Math.max(0, MIN_LOADING_MS - (Date.now() - startedAt));
    setTimeout(() => (this.loading = false), remaining);
  }
  change(status: TicketStatus) {
    this.api.status(this.id, status).subscribe({
      next: (x) => (this.ticket = x),
      error: () => (this.error = "La transición de estado no está permitida."),
    });
  }
  add() {
    if (this.commentForm.invalid) {
      this.commentForm.markAllAsTouched();
      return;
    }
    this.api
      .addComment(this.id, this.commentForm.controls.text.value)
      .subscribe({
        next: (x) => {
          this.comments = [...this.comments, x];
          this.commentForm.reset();
        },
        error: () => (this.error = "No se pudo agregar el comentario."),
      });
  }
}
