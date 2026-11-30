export type ReportLine = {
  topic: string;
  scope: string;
  count: number;
};

export type ReactionRow = {
  id: string;
  name: string;
  company: string;
  phone: string;
  email: string;
  question: string;
  topic: string | null;
  scope: string | null;
  mark: string;
  reason: string | null;
  sources: string;
  askedAt: string;
};

export type QuestionDetail = {
  id: string;
  name: string;
  company: string;
  phone: string;
  email: string;
  question: string;
  answer: string | null;
  mark: string | null;
  reason: string | null;
  askedAt: string;
};

export type ReportCell = {
  topic: string;
  scope: string;
};

const likedMark = "Beğenildi";
const dislikedMark = "Beğenilmedi";
const reasonLabels = ["Eksik kaldı", "Kaynak uymadı", "Konu dışı sayıldı"] as const;

export type IncentiveDraft = {
  approved: boolean;
  summary: string | null;
  rate: string | null;
  limit: string | null;
  deadline: string | null;
};

type AdminScreenProps = {
  signedIn: boolean;
  rows: ReportLine[];
  reactions: ReactionRow[];
  cell: ReportCell | null;
  questions: QuestionDetail[];
  opening: boolean;
  from: string;
  to: string;
  keyUpdatedAt: string | null;
  card: IncentiveDraft | null;
  error: string | null;
  onLogin: (password: string) => void;
  onRange: (from: string, to: string) => void;
  onOpen: (topic: string, scope: string) => void;
  onSaveKey: (value: string) => void;
  onApprove: () => void;
};

export function AdminScreen({
  signedIn,
  rows,
  reactions,
  cell,
  questions,
  opening,
  from,
  to,
  keyUpdatedAt,
  card,
  error,
  onLogin,
  onRange,
  onOpen,
  onSaveKey,
  onApprove,
}: AdminScreenProps) {
  if (!signedIn) {
    return (
      <form
        className="panel"
        onSubmit={(event) => {
          event.preventDefault();
          const data = new FormData(event.currentTarget);
          onLogin(String(data.get("password") ?? ""));
        }}
      >
        <h2>Giriş</h2>
        <label htmlFor="password">Parola</label>
        <input id="password" name="password" type="password" autoComplete="current-password" />
        <button type="submit">Giriş</button>
        {error ? <p className="form-error">{error}</p> : null}
      </form>
    );
  }

  return (
    <>
      <form
        className="panel"
        onSubmit={(event) => {
          event.preventDefault();
          const data = new FormData(event.currentTarget);
          onRange(String(data.get("from") ?? ""), String(data.get("to") ?? ""));
        }}
      >
        <h2>Dönem</h2>
        <div className="dates">
          <label>
            Başlangıç
            <input name="from" type="date" defaultValue={from} />
          </label>
          <label>
            Bitiş
            <input name="to" type="date" defaultValue={to} />
          </label>
        </div>
        <button type="submit">Göster</button>
      </form>
      <Attention reactions={reactions} />
      <Topics rows={rows} cell={cell} questions={questions} opening={opening} onOpen={onOpen} />
      <section className="panel">
        <h2>Teşvik kartı</h2>
        {card?.summary ? (
          <>
            <p>{card.approved ? "Onaylı" : "Onay bekliyor"}</p>
            <p>Destek oranı: {card.rate ?? "Kaynakta yok"}</p>
            <p>Üst limit: {card.limit ?? "Kaynakta yok"}</p>
            <p>Son başvuru tarihi: {card.deadline ?? "Kaynakta yok"}</p>
            <p>{card.summary}</p>
            {card.approved ? null : (
              <button type="button" onClick={onApprove}>
                Onayla
              </button>
            )}
          </>
        ) : (
          <p className="hint">Taslak yok.</p>
        )}
      </section>
      <form
        className="panel"
        onSubmit={(event) => {
          event.preventDefault();
          const data = new FormData(event.currentTarget);
          onSaveKey(String(data.get("value") ?? ""));
          event.currentTarget.reset();
        }}
      >
        <h2>Model anahtarı</h2>
        <label htmlFor="key">Yeni değer</label>
        <input id="key" name="value" type="password" autoComplete="new-password" />
        <button type="submit">Kaydet</button>
        {keyUpdatedAt ? <p className="hint">Kayıtlı. {keyUpdatedAt}</p> : <p className="hint">Değer ekranda tutulmaz.</p>}
        {error ? <p className="form-error">{error}</p> : null}
      </form>
    </>
  );
}

function Attention({ reactions }: { reactions: ReactionRow[] }) {
  const disliked = reactions.filter((row) => row.mark === dislikedMark);
  const liked = reactions.filter((row) => row.mark === likedMark).length;

  return (
    <section className="panel">
      <h2>Cevap işaretleri</h2>
      <ul className="tally" aria-label="İşaret özeti">
        <li>
          <strong>{liked}</strong> beğenildi
        </li>
        {reasonLabels.map((reason) => (
          <li key={reason}>
            <strong>{disliked.filter((row) => row.reason === reason).length}</strong> {reason}
          </li>
        ))}
      </ul>
      {disliked.length === 0 ? (
        <p className="hint">Bu aralıkta beğenilmeyen cevap yok.</p>
      ) : (
        <table aria-label="Beğenilmeyen cevaplar">
          <thead>
            <tr>
              <th>Ad</th>
              <th>Firma</th>
              <th>Telefon</th>
              <th>E-posta</th>
              <th>Soru</th>
              <th>Gerekçe</th>
              <th>Konu</th>
              <th>Kaynak</th>
            </tr>
          </thead>
          <tbody>
            {disliked.map((row) => (
              <tr key={row.id}>
                <td>{row.name}</td>
                <td>{row.company}</td>
                <td>{row.phone}</td>
                <td>{row.email}</td>
                <td>{row.question}</td>
                <td>{row.reason ?? ""}</td>
                <td>{row.topic ?? ""}</td>
                <td>{row.sources}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </section>
  );
}

function Topics({
  rows,
  cell,
  questions,
  opening,
  onOpen,
}: {
  rows: ReportLine[];
  cell: ReportCell | null;
  questions: QuestionDetail[];
  opening: boolean;
  onOpen: (topic: string, scope: string) => void;
}) {
  const grouped = new Map<string, { grounded: number; out: number }>();
  for (const row of rows) {
    const current = grouped.get(row.topic) ?? { grounded: 0, out: 0 };
    if (row.scope === "kaynaklı") {
      current.grounded += row.count;
    }
    if (row.scope === "kapsam dışı") {
      current.out += row.count;
    }
    grouped.set(row.topic, current);
  }

  const topics = [...grouped.entries()].filter(([, counts]) => counts.grounded + counts.out > 0);
  const peak = Math.max(1, ...topics.map(([, counts]) => counts.grounded + counts.out));

  return (
    <section className="panel">
      <h2>Konular</h2>
      {topics.length === 0 ? (
        <p className="hint">Bu aralıkta soru yok.</p>
      ) : (
        <ul className="topics">
          {topics.map(([topic, counts]) => {
            const total = counts.grounded + counts.out;
            return (
              <li key={topic}>
                <p>{topic}</p>
                <div className="bar-track" aria-hidden="true">
                  <div className="bar-fill" style={{ width: `${(total / peak) * 100}%` }}>
                    <span className="ground" style={{ width: `${(counts.grounded / total) * 100}%` }} />
                    <span className="out" style={{ width: `${(counts.out / total) * 100}%` }} />
                  </div>
                </div>
                <div className="counts">
                  <CountButton
                    topic={topic}
                    scope="kaynaklı"
                    count={counts.grounded}
                    pressed={cell?.topic === topic && cell.scope === "kaynaklı"}
                    onOpen={onOpen}
                  />
                  <CountButton
                    topic={topic}
                    scope="kapsam dışı"
                    count={counts.out}
                    pressed={cell?.topic === topic && cell.scope === "kapsam dışı"}
                    onOpen={onOpen}
                  />
                </div>
              </li>
            );
          })}
        </ul>
      )}
      {cell ? (
        <div className="sheet">
          <p className="hint">
            {cell.topic} · {cell.scope}
          </p>
          {opening ? <p className="hint">Sorular yükleniyor</p> : null}
          {!opening && questions.length === 0 ? <p className="hint">Bu hücrede soru yok.</p> : null}
          {questions.map((item) => (
            <article key={item.id}>
              <p className="who">{[item.name, item.company, item.phone, item.email].filter(Boolean).join(" · ")}</p>
              <h3>{item.question}</h3>
              {item.answer ? <p className="sheet-answer">{item.answer}</p> : null}
              {item.mark ? (
                <p className="hint">
                  {item.mark}
                  {item.reason ? ` · ${item.reason}` : ""}
                </p>
              ) : null}
            </article>
          ))}
        </div>
      ) : null}
    </section>
  );
}

function CountButton({
  topic,
  scope,
  count,
  pressed,
  onOpen,
}: {
  topic: string;
  scope: string;
  count: number;
  pressed: boolean;
  onOpen: (topic: string, scope: string) => void;
}) {
  return (
    <button
      type="button"
      aria-pressed={pressed}
      disabled={count === 0}
      onClick={() => onOpen(topic, scope)}
    >
      {count} {scope}
    </button>
  );
}
