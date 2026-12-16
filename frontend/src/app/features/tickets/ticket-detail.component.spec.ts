import { ComponentFixture, TestBed } from "@angular/core/testing";
import { provideHttpClient } from "@angular/common/http";
import { ActivatedRoute } from "@angular/router";
import { of, throwError } from "rxjs";
import { TicketDetailComponent } from "./ticket-detail.component";
import { TicketsService } from "../../core/tickets.service";
import { AuthService } from "../../core/auth.service";
import { Comment, Ticket } from "../../core/models";

const ticket: Ticket = {
  id: "ticket-1",
  title: "Portal access failure",
  description: "The support portal is not available.",
  priority: "High",
  status: "Open",
  createdAt: "2026-12-16T10:00:00Z",
  updatedAt: "2026-12-16T10:00:00Z",
  createdBy: "operator@example.test",
  createdByUserId: null,
};

const comment: Comment = {
  id: "comment-1",
  ticketId: "ticket-1",
  text: "Access logs were requested.",
  createdAt: "2026-12-16T10:05:00Z",
  createdBy: "operator@example.test",
  createdByUserId: null,
};

describe("TicketDetailComponent", () => {
  let fixture: ComponentFixture<TicketDetailComponent>;
  let api: jasmine.SpyObj<TicketsService>;
  let auth: jasmine.SpyObj<AuthService>;

  beforeEach(() => {
    api = jasmine.createSpyObj<TicketsService>("TicketsService", [
      "get",
      "comments",
      "addComment",
      "status",
    ]);
    api.get.and.returnValue(of(ticket));
    api.comments.and.returnValue(of([comment]));
    api.addComment.and.returnValue(of({ ...comment, id: "comment-2" }));
    api.status.and.returnValue(of({ ...ticket, status: "InProgress" }));
    auth = jasmine.createSpyObj<AuthService>("AuthService", ["isSupervisor"]);
    auth.isSupervisor.and.returnValue(false);

    TestBed.configureTestingModule({
      imports: [TicketDetailComponent],
      providers: [
        { provide: TicketsService, useValue: api },
        { provide: AuthService, useValue: auth },
        provideHttpClient(),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: { get: () => "ticket-1" } } },
        },
      ],
    });

    fixture = TestBed.createComponent(TicketDetailComponent);
    fixture.detectChanges();
  });

  it("renders the ticket and existing comments", () => {
    expect(fixture.nativeElement.textContent).toContain(
      "Portal access failure",
    );
    expect(fixture.nativeElement.textContent).toContain(
      "Access logs were requested.",
    );
  });

  it("shows the restriction message to Agent", () => {
    expect(fixture.nativeElement.textContent).toContain(
      "Solo un supervisor puede cambiar el estado.",
    );
    expect(fixture.nativeElement.querySelector(".steps")).toBeNull();
  });

  it("shows status controls to Supervisor", () => {
    auth.isSupervisor.and.returnValue(true);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector(".steps")).not.toBeNull();
    expect(fixture.nativeElement.textContent).not.toContain(
      "Solo un supervisor puede cambiar el estado.",
    );
  });

  it("does not publish an invalid comment", () => {
    fixture.componentInstance.commentForm.setValue({ text: "x" });

    fixture.componentInstance.add();

    expect(api.addComment).not.toHaveBeenCalled();
  });

  it("adds a valid comment through the service", () => {
    fixture.componentInstance.commentForm.setValue({
      text: "More information.",
    });

    fixture.componentInstance.add();

    expect(api.addComment).toHaveBeenCalledWith(
      "ticket-1",
      "More information.",
    );
    expect(fixture.componentInstance.comments.length).toBe(2);
  });

  it("shows a specific message when the ticket does not exist", () => {
    api.get.and.returnValue(throwError(() => ({ status: 404 })));
    const errorFixture = TestBed.createComponent(TicketDetailComponent);

    errorFixture.detectChanges();

    expect(errorFixture.componentInstance.error).toBe("Ticket no encontrado.");
  });
});
