import {
  PRIORITIES,
  PRIORITY_LABELS,
  STATUSES,
  STATUS_LABELS,
  type TicketSummary,
} from '../types';

interface SummaryPanelProps {
  summary: TicketSummary | null;
  loading: boolean;
  error: string | null;
  onRetry: () => void;
}

export function SummaryPanel({ summary, loading, error, onRetry }: SummaryPanelProps) {
  return (
    <section className="panel" aria-labelledby="summary-heading" aria-busy={loading}>
      <h2 id="summary-heading">Summary</h2>
      {error ? (
        <div className="message error" role="alert">
          <p>Couldn't load the summary. {error}</p>
          <button type="button" onClick={onRetry}>
            Try again
          </button>
        </div>
      ) : !summary ? (
        <p className="message" role="status">
          Loading summary…
        </p>
      ) : (
        <>
          <p className="summary-total">
            {summary.total} {summary.total === 1 ? 'ticket' : 'tickets'} in total
          </p>
          <CountBars
            title="By status"
            keys={STATUSES}
            labels={STATUS_LABELS}
            counts={summary.by_status}
            total={summary.total}
          />
          <CountBars
            title="By priority"
            keys={PRIORITIES}
            labels={PRIORITY_LABELS}
            counts={summary.by_priority}
            total={summary.total}
          />
        </>
      )}
    </section>
  );
}

// K is the set of keys, such as the statuses. The generic type makes keys, labels and counts match.
interface CountBarsProps<K extends string> {
  title: string;
  keys: K[];
  labels: Record<K, string>;
  counts: Record<K, number>;
  total: number;
}

function CountBars<K extends string>({ title, keys, labels, counts, total }: CountBarsProps<K>) {
  return (
    <div className="count-bars">
      <h3>{title}</h3>
      <ul>
        {keys.map((key) => (
          <li key={key}>
            <span className="count-label">{labels[key]}</span>
            {/* The bar is decoration; the number beside it gives the same information. */}
            <span className="count-bar" aria-hidden="true">
              <span className={`count-fill fill-${key}`} style={{ width: `${total ? (counts[key] / total) * 100 : 0}%` }} />
            </span>
            <span className="count-value">{counts[key]}</span>
          </li>
        ))}
      </ul>
    </div>
  );
}
