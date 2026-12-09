import { describe, expect, it } from "vitest";
import { zonedDateTimeToUtcIso } from "./zonedTime";

describe("zonedDateTimeToUtcIso", () => {
  it.each([
    ["2027-06-15T18:00", "America/New_York", "2027-06-15T22:00:00.000Z"],
    ["2027-06-15T18:00", "Europe/Tallinn", "2027-06-15T15:00:00.000Z"],
    ["2027-01-15T09:30", "Europe/Tallinn", "2027-01-15T07:30:00.000Z"],
  ] as const)("%s %s -> %s", (dateTime, tz, expected) => {
    expect(zonedDateTimeToUtcIso(dateTime, tz)).toBe(expected);
  });
});
