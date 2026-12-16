import { Injectable, inject } from "@angular/core";
import { HttpClient, HttpParams } from "@angular/common/http";
import { Observable } from "rxjs";
import { Comment, Page, Priority, Ticket, TicketStatus } from "./models";
import { environment } from "../../environments/environment";
@Injectable({ providedIn: "root" })
export class TicketsService {
  private http = inject(HttpClient);
  private base = `${environment.apiUrl}/api/tickets`;
  list(filters: {
    status?: string;
    priority?: string;
    q?: string;
    page: number;
    pageSize: number;
  }): Observable<Page<Ticket>> {
    let params = new HttpParams()
      .set("page", filters.page)
      .set("pageSize", filters.pageSize);
    for (const [key, value] of Object.entries(filters))
      if (value && key !== "page" && key !== "pageSize")
        params = params.set(key, value);
    return this.http.get<Page<Ticket>>(this.base, { params });
  }
  get(id: string) {
    return this.http.get<Ticket>(`${this.base}/${id}`);
  }
  create(input: { title: string; description: string; priority: Priority }) {
    return this.http.post<Ticket>(this.base, input);
  }
  status(id: string, status: TicketStatus) {
    return this.http.patch<Ticket>(`${this.base}/${id}/status`, { status });
  }
  comments(id: string) {
    return this.http.get<Comment[]>(`${this.base}/${id}/comments`);
  }
  addComment(id: string, text: string) {
    return this.http.post<Comment>(`${this.base}/${id}/comments`, { text });
  }
}
