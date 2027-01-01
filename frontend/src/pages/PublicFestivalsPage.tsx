import { useQuery } from "@tanstack/react-query";
import { getPublicFestivals } from "../api/publicFestivalsApi";
import { StatusAlert } from "../components/StatusAlert";
import { Link } from "react-router-dom";

export function PublicFestivalsPage() {
  const { data, error, isError, isPending } = useQuery({
    queryKey: ["publicFestivals"],
    queryFn: getPublicFestivals,
  });

  return (
    <div className="mx-auto w-full max-w-[72rem] space-y-6 px-4 py-8 sm:px-6 lg:px-10">
      <h1 className="text-[32px] font-semibold tracking-tight text-text">
        Festivals
      </h1>

      {isPending && <p className="text-muted">Loading festivals...</p>}

      {isError && (
        <StatusAlert tone="error" title="Error">
          {error.message}
        </StatusAlert>
      )}

      {data?.length === 0 && (
        <p className="text-muted">No festivals on sale yet.</p>
      )}

      {data && data.length > 0 && (
        <ul className="divide-y divide-border rounded-[6px] border border-border bg-surface">
          {data.map((festival) => (
            <li key={festival.id} className="px-5 py-4">
              <h2 className="font-semibold text-text">
                <Link to={`/festivals/${festival.id}`}>{festival.name}</Link>
              </h2>
              <p className="text-[14px] text-muted">
                {festival.location} ·{" "}
                {new Date(festival.startDate).toLocaleDateString("en-GB", {
                  timeZone: festival.timeZone,
                })}
              </p>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
