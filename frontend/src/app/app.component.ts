import { Component } from "@angular/core";
import { RouterOutlet } from "@angular/router";
@Component({
  selector: "app-root",
  standalone: true,
  imports: [RouterOutlet],
  template:
    '<header><div class="shell"><span class="eyebrow">OPERATIONS DESK</span><h1>Tickets de soporte</h1></div></header><main class="shell"><router-outlet /></main>',
})
export class AppComponent {}
