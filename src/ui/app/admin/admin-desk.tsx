"use client";

import { useEffect, useState } from "react";
import {
  AdminScreen,
  type IncentiveDraft,
  type QuestionDetail,
  type ReactionRow,
  type ReportCell,
  type ReportLine,
} from "./admin-screen";

function day(offset: number) {
  const date = new Date();
  date.setUTCDate(date.getUTCDate() + offset);
  return date.toISOString().slice(0, 10);
}

export function AdminDesk() {
  const [signedIn, setSignedIn] = useState(false);
  const [rows, setRows] = useState<ReportLine[]>([]);
  const [reactions, setReactions] = useState<ReactionRow[]>([]);
  const [cell, setCell] = useState<ReportCell | null>(null);
  const [questions, setQuestions] = useState<QuestionDetail[]>([]);
  const [opening, setOpening] = useState(false);
  const [from, setFrom] = useState(day(-30));
  const [to, setTo] = useState(day(1));
  const [keyUpdatedAt, setKeyUpdatedAt] = useState<string | null>(null);
  const [card, setCard] = useState<IncentiveDraft | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [ready, setReady] = useState(false);

  async function load(start: string, end: string) {
    const response = await fetch(`/api/admin/report?from=${start}&to=${end}`);
    if (response.status === 401) {
      setSignedIn(false);
      setRows([]);
      setReactions([]);
      setCell(null);
      setQuestions([]);
      setCard(null);
      return;
    }

    if (!response.ok) {
      setError("Rapor alınamadı.");
      return;
    }

    setCell(null);
    setQuestions([]);
    setRows((await response.json()) as ReportLine[]);
    const reactionsResponse = await fetch(`/api/admin/reactions?from=${start}&to=${end}`);
    if (reactionsResponse.ok) {
      setReactions((await reactionsResponse.json()) as ReactionRow[]);
    }
    const cardResponse = await fetch("/api/incentive-card");
    if (cardResponse.ok) {
      setCard((await cardResponse.json()) as IncentiveDraft);
    }

    setSignedIn(true);
    setError(null);
  }

  useEffect(() => {
    void load(from, to).finally(() => setReady(true));
  }, [from, to]);

  if (!ready) {
    return <p className="hint">Yükleniyor</p>;
  }

  return (
    <AdminScreen
      signedIn={signedIn}
      rows={rows}
      reactions={reactions}
      cell={cell}
      questions={questions}
      opening={opening}
      from={from}
      to={to}
      keyUpdatedAt={keyUpdatedAt}
      card={card}
      error={error}
      onLogin={async (password) => {
        const response = await fetch("/api/admin/session", {
          method: "POST",
          headers: { "content-type": "application/json" },
          body: JSON.stringify({ password }),
        });
        if (!response.ok) {
          const body = (await response.json()) as { error?: string };
          setError(body.error ?? "Parola kabul edilmedi.");
          return;
        }

        setError(null);
        await load(from, to);
      }}
      onRange={(start, end) => {
        setFrom(start);
        setTo(end);
      }}
      onOpen={async (topic, scope) => {
        if (cell?.topic === topic && cell.scope === scope) {
          setCell(null);
          setQuestions([]);
          return;
        }

        setCell({ topic, scope });
        setQuestions([]);
        setOpening(true);
        try {
          const response = await fetch(
            `/api/admin/questions?from=${from}&to=${to}&topic=${encodeURIComponent(topic)}&scope=${encodeURIComponent(scope)}`,
          );
          if (response.ok) {
            setQuestions((await response.json()) as QuestionDetail[]);
          }
        } finally {
          setOpening(false);
        }
      }}
      onSaveKey={async (value) => {
        const response = await fetch("/api/admin/key", {
          method: "POST",
          headers: { "content-type": "application/json" },
          body: JSON.stringify({ value }),
        });
        if (!response.ok) {
          const body = (await response.json()) as { error?: string };
          setError(body.error ?? "Anahtar kaydedilemedi.");
          return;
        }

        const body = (await response.json()) as { updatedAt?: string };
        const when = body.updatedAt ? new Date(body.updatedAt).toLocaleString("tr-TR") : "";
        setKeyUpdatedAt(when);
        setError(null);
      }}
      onApprove={async () => {
        const response = await fetch("/api/incentive-card/approval", { method: "POST" });
        if (!response.ok) {
          const body = (await response.json()) as { error?: string };
          setError(body.error ?? "Kart onaylanamadı.");
          return;
        }

        setCard((await response.json()) as IncentiveDraft);
        setError(null);
      }}
    />
  );
}
