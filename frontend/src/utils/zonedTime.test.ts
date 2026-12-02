import { describe, expect, it } from "vitest";
import { zonedDateToUtcIso } from "./zonedTime";

describe("zonedDateToUtcIso", () => {
  it.each([
    ["2027-06-15", "Europe/Tallinn", "start", "2027-06-14T21:00:00.000Z"],
    ["2027-01-15", "Europe/Tallinn", "start", "2027-01-14T22:00:00.000Z"],
    ["2027-06-15", "Europe/Tallinn", "end", "2027-06-15T20:59:59.000Z"],
    ["2027-06-15", "America/New_York", "start", "2027-06-15T04:00:00.000Z"],
    ["2027-06-15", "UTC", "start", "2027-06-15T00:00:00.000Z"],
    ["2027-03-28", "Europe/Tallinn", "start", "2027-03-27T22:00:00.000Z"],
    ["2027-03-28", "Europe/Tallinn", "end", "2027-03-28T20:59:59.000Z"],
  ] as const)("%s %s %s -> %s", (date, tz, boundary, expected) => {
    expect(zonedDateToUtcIso(date, tz, boundary)).toBe(expected);
  });
});
