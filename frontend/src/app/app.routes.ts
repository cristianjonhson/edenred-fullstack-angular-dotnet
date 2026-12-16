import { Routes } from "@angular/router";
export const routes: Routes = [
  {
    path: "",
    loadComponent: () =>
      import("./features/tickets/ticket-list.component").then(
        (m) => m.TicketListComponent,
      ),
  },
  {
    path: "tickets/:id",
    loadComponent: () =>
      import("./features/tickets/ticket-detail.component").then(
        (m) => m.TicketDetailComponent,
      ),
  },
  { path: "**", redirectTo: "" },
];
