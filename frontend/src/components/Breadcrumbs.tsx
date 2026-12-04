import { Link } from "react-router-dom";

export type BreadcrumbItem = {
  label: string;
  to?: string;
};

export function Breadcrumbs({ items }: { items: BreadcrumbItem[] }) {
  return (
    <nav aria-label="Breadcrumb">
      <ol className="flex items-center gap-2 text-[14px]">
        {items.map((item, index) => {
          const isLast = index === items.length - 1;

          return (
            <li
              key={item.to ?? item.label}
              className={`flex items-center gap-2 ${isLast ? "min-w-0" : ""}`}
            >
              {isLast ? (
                <span
                  className="min-w-0 truncate text-text"
                  aria-current="page"
                >
                  {item.label}
                </span>
              ) : item.to ? (
                <Link
                  to={item.to}
                  className="text-muted underline-offset-2 transition-colors hover:text-text focus-visible:ring-2 focus-visible:ring-accent focus-visible:outline-none"
                >
                  {item.label}
                </Link>
              ) : (
                <span className="text-muted">{item.label}</span>
              )}

              {!isLast && (
                <span aria-hidden="true" className="text-muted/60">
                  /
                </span>
              )}
            </li>
          );
        })}
      </ol>
    </nav>
  );
}
