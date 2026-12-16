import { TestBed } from "@angular/core/testing";
import { AppComponent } from "./app.component";

describe("AppComponent", () => {
  it("creates the application shell", async () => {
    const fixture = TestBed.createComponent(AppComponent);

    await fixture.whenStable();

    expect(fixture.componentInstance).toBeTruthy();
  });
});
