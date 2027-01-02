import { useQuery } from "@tanstack/react-query";
import { useParams } from "react-router-dom";
import {
  getPublicFestival,
  getPublicTicketTypes,
} from "../api/publicFestivalsApi";
import { StatusAlert } from "../components/StatusAlert";
import { TicketPurchase } from "../components/TicketPurchase";

export function PublicFestivalPage() {
  const { festivalId } = useParams();

  const {
    data: festivalData,
    error: festivalError,
    isError: isErrorFestival,
    isPending: isPendingFestival,
  } = useQuery({
    queryKey: ["publicFestivals", festivalId],
    queryFn: () => getPublicFestival(festivalId!),
  });

  const {
    data: ticketTypeData,
    error: ticketTypeError,
    isError: isErrorTicketType,
    isPending: isPendingTicketType,
  } = useQuery({
    queryKey: ["publicFestivals", festivalId, "ticketTypes"],
    queryFn: () => getPublicTicketTypes(festivalId!),
  });

  return (
    <div className="mx-auto w-full max-w-[72rem] space-y-6 px-4 py-8 sm:px-6 lg:px-10">
      {isPendingFestival && <p className="text-muted">Loading festival...</p>}

      {isErrorFestival && (
        <StatusAlert tone="error" title="Error">
          {festivalError.message}
        </StatusAlert>
      )}

      {festivalData && (
        <>
          <div>
            <h1 className="text-[32px] font-semibold tracking-tight text-text">
              {festivalData.name}
            </h1>
            <p className="text-muted">{festivalData.location}</p>
            {festivalData.description && (
              <p className="mt-3 text-text">{festivalData.description}</p>
            )}
          </div>

          <h2 className="text-[20px] font-semibold text-text">Tickets</h2>

          {isPendingTicketType && (
            <p className="text-muted">Loading tickets...</p>
          )}

          {isErrorTicketType && (
            <StatusAlert tone="error" title="Error">
              {ticketTypeError.message}
            </StatusAlert>
          )}

          {ticketTypeData?.length === 0 && (
            <p className="text-muted">No tickets yet.</p>
          )}

          {ticketTypeData && ticketTypeData.length > 0 && (
            <TicketPurchase
              festivalId={festivalId!}
              ticketTypes={ticketTypeData}
            />
          )}
        </>
      )}
    </div>
  );
}
