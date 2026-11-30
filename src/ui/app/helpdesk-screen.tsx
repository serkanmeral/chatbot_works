"use client";

import { useEffect, useRef, useState } from "react";

export type HelpdeskSource = {
  code: string;
  title: string;
};

export type HelpdeskQuestion = {
  id: string;
  name: string;
  text: string;
  askedAt: string;
  topic: string | null;
  scope: string | null;
  answer: string | null;
  sources: HelpdeskSource[];
  mark: string | null;
  reason: string | null;
};

export const likedMark = "Beğenildi";
export const dislikedMark = "Beğenilmedi";
export const answerReasons = ["Eksik kaldı", "Kaynak uymadı", "Konu dışı sayıldı"] as const;

export type VisitorCard = {
  name: string;
  company: string;
  phone: string;
  email: string;
};

export type HelpdeskConversation = {
  id: string;
  name: string;
  company: string;
  phone: string;
  email: string;
  questions: HelpdeskQuestion[];
};

type HelpdeskScreenProps = {
  conversation: HelpdeskConversation | null;
  error: string | null;
  pending?: string | null;
  waiting?: boolean;
  onIdentify: (card: VisitorCard) => void;
  onAsk: (text: string) => void;
  onRate: (questionId: string, mark: string, reason: string | null) => Promise<void> | void;
};

function Thumb({ down = false }: { down?: boolean }) {
  return (
    <svg className={down ? "thumb down" : "thumb"} viewBox="0 0 24 24" aria-hidden="true">
      <path d="M2 10h4v12H2zM22 11.5c0-.83-.67-1.5-1.5-1.5h-5.09l.72-3.47.03-.32c0-.41-.17-.79-.44-1.06L14.17 4 7.59 10.59C7.22 10.95 7 11.45 7 12v8c0 1.1.9 2 2 2h7.5c.83 0 1.54-.5 1.84-1.22l2.54-6.03c.08-.23.12-.47.12-.72v-1.53z" />
    </svg>
  );
}

function AnswerText({ text }: { text: string }) {
  if (!text.includes("**")) {
    return text;
  }

  const parts = text.split(/(\*\*[^*]+\*\*)/g);
  return parts.map((part, index) =>
    part.startsWith("**") && part.endsWith("**") ? (
      <strong key={index}>{part.slice(2, -2)}</strong>
    ) : (
      <span key={index}>{part}</span>
    ),
  );
}

export function HelpdeskScreen({
  conversation,
  error,
  pending = null,
  waiting = false,
  onIdentify,
  onAsk,
  onRate,
}: HelpdeskScreenProps) {
  const pendingRef = useRef<HTMLLIElement>(null);
  const [choosing, setChoosing] = useState<string | null>(null);
  const [savingId, setSavingId] = useState<string | null>(null);

  async function choose(questionId: string, mark: string, reason: string | null) {
    setSavingId(questionId);
    try {
      await onRate(questionId, mark, reason);
      setChoosing(mark === dislikedMark ? questionId : null);
    } finally {
      setSavingId(null);
    }
  }

  useEffect(() => {
    pendingRef.current?.scrollIntoView?.({ block: "nearest" });
  }, [pending, waiting, error]);
  if (!conversation) {
    return (
      <form
        className="gate"
        onSubmit={(event) => {
          event.preventDefault();
          const data = new FormData(event.currentTarget);
          onIdentify({
            name: String(data.get("name") ?? ""),
            company: String(data.get("company") ?? ""),
            phone: String(data.get("phone") ?? ""),
            email: String(data.get("email") ?? ""),
          });
        }}
      >
        <p className="gate-line">Sohbete başlamadan ad, firma, telefon ve e-posta yazın.</p>
        <label htmlFor="visitor-name">Adınız Soyadınız</label>
        <input id="visitor-name" name="name" autoComplete="name" />
        <label htmlFor="visitor-company">Firma Adı</label>
        <input id="visitor-company" name="company" autoComplete="organization" />
        <label htmlFor="visitor-phone">İletişim Numarası</label>
        <input id="visitor-phone" name="phone" type="tel" autoComplete="tel" />
        <label htmlFor="visitor-email">Eposta Adresiniz</label>
        <input id="visitor-email" name="email" type="email" autoComplete="email" />
        <button type="submit">Devam</button>
        {error ? <p className="form-error">{error}</p> : null}
      </form>
    );
  }

  return (
    <section className="thread">
      <h1>KOSGEB Yeşil Sanayi Destek Programı - Bilgilendirme Aracı</h1>
      <p className="thread-hint">Lütfen sormak istediğiniz soruları ilgili alana yazıp enter a basınız</p>
      <p className="seat">{conversation.company ? `${conversation.name} · ${conversation.company}` : conversation.name}</p>
      <ul className="turns">
        {conversation.questions.map((question, index) => {
          const fresh = index === conversation.questions.length - 1;
          return (
            <li key={question.id} className={fresh ? "turn fresh" : "turn"}>
              <p className="ask">{question.text}</p>
              {question.answer ? (
                <p className={question.scope === "kapsam dışı" ? "out-of-scope" : "answer"}>
                  <AnswerText text={question.answer} />
                </p>
              ) : null}
              {question.scope === "kaynaklı" && question.sources.length > 0 ? (
                <ul className="citations" aria-label="Kaynak">
                  {question.sources.map((source) => (
                    <li key={source.code}>{source.title}</li>
                  ))}
                </ul>
              ) : null}
              {question.answer ? (
                <div className="marks">
                  <div role="group" aria-label="Cevap işareti">
                    <button
                      type="button"
                      aria-pressed={question.mark === likedMark}
                      disabled={savingId === question.id}
                      onClick={() => void choose(question.id, likedMark, null)}
                    >
                      <Thumb />
                      {likedMark}
                    </button>
                    <button
                      type="button"
                      aria-pressed={question.mark === dislikedMark}
                      disabled={savingId === question.id}
                      onClick={() => setChoosing(question.id)}
                    >
                      <Thumb down />
                      {dislikedMark}
                    </button>
                  </div>
                  {question.mark === dislikedMark || choosing === question.id ? (
                    <div role="group" aria-label="Gerekçe">
                      {answerReasons.map((reason) => (
                        <button
                          key={reason}
                          type="button"
                          aria-pressed={question.reason === reason}
                          disabled={savingId === question.id}
                          onClick={() => void choose(question.id, dislikedMark, reason)}
                        >
                          {reason}
                        </button>
                      ))}
                    </div>
                  ) : null}
                </div>
              ) : null}
            </li>
          );
        })}
        {pending ? (
          <li ref={pendingRef} className="turn fresh" aria-busy={waiting}>
            <p className="ask">{pending}</p>
            <p className={waiting ? "wait" : "wait failed"} role="status">
              {waiting ? "Cevap yazılıyor" : (error ?? "Cevap oluşmadı.")}
            </p>
          </li>
        ) : null}
      </ul>
      <form
        className="composer"
        onSubmit={(event) => {
          event.preventDefault();
          if (waiting) {
            return;
          }

          const data = new FormData(event.currentTarget);
          const text = String(data.get("text") ?? "");
          if (!text.trim()) {
            return;
          }

          onAsk(text);
          event.currentTarget.reset();
        }}
      >
        <label htmlFor="question-text">Sorunuz</label>
        <textarea
          id="question-text"
          name="text"
          rows={2}
          disabled={waiting}
          onKeyDown={(event) => {
            if (event.key !== "Enter" || event.shiftKey) {
              return;
            }

            event.preventDefault();
            event.currentTarget.form?.requestSubmit();
          }}
        />
        <button type="submit" disabled={waiting}>
          Gönder
        </button>
        {error && !pending ? <p className="form-error">{error}</p> : null}
      </form>
    </section>
  );
}
