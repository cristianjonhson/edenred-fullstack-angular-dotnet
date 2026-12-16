import { Routes } from "@angular/router";
import { authGuard } from "./core/auth.guard";
export const routes: Routes = [
  {
    path: "login",
    loadComponent: () =>
      import("./features/auth/login.component").then((m) => m.LoginComponent),
  },
  {
    path: "forbidden",
    loadComponent: () =>
      import("./features/auth/forbidden.component").then(
        (m) => m.ForbiddenComponent,
      ),
  },
  {
    path: "",
    canActivate: [authGuard],
    loadComponent: () =>
      import("./features/tickets/ticket-list.component").then(
        (m) => m.TicketListComponent,
      ),
  },
  {
    path: "tickets/:id",
    canActivate: [authGuard],
    loadComponent: () =>
      import("./features/tickets/ticket-detail.component").then(
        (m) => m.TicketDetailComponent,
      ),
  },
  { path: "**", redirectTo: "" },
];
