import { HttpInterceptorFn } from "@angular/common/http";

export const USER_HEADER = "X-User";

export const userInterceptor: HttpInterceptorFn = (req, next) =>
  next(req.clone({ setHeaders: { [USER_HEADER]: "operator@example.com" } }));
