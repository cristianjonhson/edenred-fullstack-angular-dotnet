import { TestBed } from "@angular/core/testing";
import { provideHttpClient } from "@angular/common/http";
import { provideRouter } from "@angular/router";
import { AppComponent } from "./app.component";

describe("AppComponent", () => {
  it("creates the application shell", async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideRouter([])],
    });
    const fixture = TestBed.createComponent(AppComponent);

    await fixture.whenStable();

    expect(fixture.componentInstance).toBeTruthy();
  });
});
