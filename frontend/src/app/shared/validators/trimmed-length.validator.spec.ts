import { FormControl } from "@angular/forms";
import { trimmedLength } from "./trimmed-length.validator";

describe("trimmedLength", () => {
  const validator = trimmedLength(5, 10);

  it("validates the normalized value", () => {
    expect(validator(new FormControl("a    "))).toEqual({
      minlength: { requiredLength: 5, actualLength: 1 },
    });
    expect(validator(new FormControl("  valid  "))).toBeNull();
  });

  it("leaves required validation to Validators.required", () => {
    expect(validator(new FormControl(""))).toBeNull();
  });
});
