import { CircleAlert } from "lucide-react";

export function FieldError({ id, message }: { id: string; message?: string }) {
  if (!message) return null;

  return (
    <p
      id={id}
      className="mt-1 flex items-start gap-1.5 text-[13px] text-conflict"
    >
      <CircleAlert size={14} aria-hidden="true" className="mt-[2px] shrink-0" />
      <span>{message}</span>
    </p>
  );
}
