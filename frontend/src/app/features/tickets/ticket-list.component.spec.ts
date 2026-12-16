import { ComponentFixture, TestBed, fakeAsync, tick } from "@angular/core/testing";
import { provideRouter } from "@angular/router";
import { of, throwError } from "rxjs";
import { TicketListComponent } from "./ticket-list.component";
import { TicketsService } from "../../core/tickets.service";
import { Page, Ticket } from "../../core/models";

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

const page = (items: Ticket[]): Page<Ticket> => ({
  items,
  page: 1,
  pageSize: 8,
  totalItems: items.length,
});

describe("TicketListComponent", () => {
  let fixture: ComponentFixture<TicketListComponent>;
  let api: jasmine.SpyObj<TicketsService>;

  beforeEach(() => {
    api = jasmine.createSpyObj<TicketsService>("TicketsService", [
      "list",
      "create",
    ]);
    api.list.and.returnValue(of(page([ticket])));

    TestBed.configureTestingModule({
      imports: [TicketListComponent],
      providers: [
        provideRouter([]),
        { provide: TicketsService, useValue: api },
      ],
    });

    fixture = TestBed.createComponent(TicketListComponent);
    fixture.detectChanges();
  });

  it("renders a ticket returned by the service", () => {
    expect(fixture.nativeElement.textContent).toContain(
      "Portal access failure",
    );
    expect(fixture.nativeElement.textContent).toContain("High");
  });

  it("shows the empty state when the page has no tickets", fakeAsync(() => {
    api.list.and.returnValue(of(page([])));

    fixture.componentInstance.load();
    fixture.detectChanges();
    tick(250);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain(
      "No hay tickets que coincidan con los filtros.",
    );
  }));

  it("marks invalid creation fields and does not call the API", () => {
    fixture.componentInstance.form.setValue({
      title: "bad",
      description: "short",
      priority: "High",
    });

    fixture.componentInstance.create();

    expect(fixture.componentInstance.form.invalid).toBeTrue();
    expect(api.create).not.toHaveBeenCalled();
  });

  it("shows an error and recovers when retry succeeds", () => {
    api.list.and.returnValues(
      throwError(() => ({ status: 500 })),
      of(page([ticket])),
    );

    fixture.componentInstance.load();
    fixture.detectChanges();
    expect(fixture.componentInstance.listError).toContain("HTTP 500");

    (
      fixture.nativeElement.querySelector(
        ".error-state button",
      ) as HTMLButtonElement
    ).click();
    fixture.detectChanges();
    expect(fixture.componentInstance.listError).toBe("");
    expect(fixture.componentInstance.data?.items.length).toBe(1);
  });

  it("shows a validation message for a bad list request", () => {
    api.list.and.returnValue(throwError(() => ({ status: 400 })));

    fixture.componentInstance.load();

    expect(fixture.componentInstance.listError).toBe(
      "Revisa los datos ingresados.",
    );
  });
});
