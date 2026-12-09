function getOffsetMs(date: Date, timeZone: string): number {
  const parts = new Intl.DateTimeFormat("en-US", {
    timeZone,
    hourCycle: "h23",
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
    second: "2-digit",
  }).formatToParts(date);

  const p = Object.fromEntries(parts.map((x) => [x.type, Number(x.value)]));

  const wallAsUtc = Date.UTC(
    p.year,
    p.month - 1,
    p.day,
    p.hour,
    p.minute,
    p.second,
  );

  return wallAsUtc - Math.floor(date.getTime() / 1000) * 1000;
}

function wallTimeToUtcIso(
  year: number,
  month: number,
  day: number,
  hours: number,
  minutes: number,
  seconds: number,
  timeZone: string,
): string {
  const wallAsUtc = Date.UTC(year, month - 1, day, hours, minutes, seconds);

  let utc = wallAsUtc - getOffsetMs(new Date(wallAsUtc), timeZone);

  utc = wallAsUtc - getOffsetMs(new Date(utc), timeZone);

  return new Date(utc).toISOString();
}

export function zonedDateToUtcIso(
  date: string,
  timeZone: string,
  boundary: "start" | "end",
): string {
  const [year, month, day] = date.split("-").map(Number);
  const [hours, minutes, seconds] =
    boundary === "start" ? [0, 0, 0] : [23, 59, 59];

  return wallTimeToUtcIso(year, month, day, hours, minutes, seconds, timeZone);
}

export function zonedDateTimeToUtcIso(
  dateTime: string,
  timeZone: string,
): string {
  const [year, month, day, hours, minutes, seconds = 0] = dateTime
    .split(/[-T:]/)
    .map(Number);

  return wallTimeToUtcIso(year, month, day, hours, minutes, seconds, timeZone);
}
