import { bootstrapApplication } from "@angular/platform-browser";
import { provideHttpClient, withInterceptors } from "@angular/common/http";
import { provideRouter } from "@angular/router";
import { AppComponent } from "./app/app.component";
import { routes } from "./app/app.routes";
import { userInterceptor } from "./app/core/user.interceptor";
bootstrapApplication(AppComponent, {
  providers: [
    provideHttpClient(withInterceptors([userInterceptor])),
    provideRouter(routes),
  ],
}).catch(console.error);
