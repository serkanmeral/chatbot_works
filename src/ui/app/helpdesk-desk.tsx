"use client";

import { useEffect, useState } from "react";
import { HelpdeskScreen, type HelpdeskConversation, type HelpdeskQuestion, type VisitorCard } from "./helpdesk-screen";

const storageKey = "carbonit.conversationId";

export function HelpdeskDesk() {
  const [conversation, setConversation] = useState<HelpdeskConversation | null>(null);
  const [ready, setReady] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [pending, setPending] = useState<string | null>(null);
  const [waiting, setWaiting] = useState(false);

  useEffect(() => {
    document.documentElement.classList.toggle("desk-open", conversation !== null);
    return () => document.documentElement.classList.remove("desk-open");
  }, [conversation]);

  useEffect(() => {
    const savedId = sessionStorage.getItem(storageKey);
    if (!savedId) {
      setReady(true);
      return;
    }

    fetch(`/api/conversations/${savedId}`)
      .then(async (response) => {
        if (!response.ok) {
          sessionStorage.removeItem(storageKey);
          return;
        }

        setConversation((await response.json()) as HelpdeskConversation);
      })
      .finally(() => setReady(true));
  }, []);

  async function identify(card: VisitorCard) {
    setError(null);
    const response = await fetch("/api/conversations", {
      method: "POST",
      headers: { "content-type": "application/json" },
      body: JSON.stringify(card),
    });
    const body = (await response.json()) as HelpdeskConversation & { error?: string };
    if (!response.ok) {
      setError(body.error ?? "Ad, firma, telefon ve e-posta gerekli.");
      return;
    }

    sessionStorage.setItem(storageKey, body.id);
    setConversation({ ...body, questions: body.questions ?? [] });
  }

  async function rate(questionId: string, mark: string, reason: string | null) {
    if (!conversation) {
      return;
    }

    setError(null);
    const response = await fetch(`/api/conversations/${conversation.id}/questions/${questionId}/reaction`, {
      method: "POST",
      headers: { "content-type": "application/json" },
      body: JSON.stringify({ mark, reason }),
    });
    const body = (await response.json()) as { mark?: string; reason?: string | null; error?: string };
    if (!response.ok) {
      setError(body.error ?? "İşaret kaydedilemedi.");
      return;
    }

    setConversation((current) => {
      if (!current) {
        return current;
      }

      return {
        ...current,
        questions: current.questions.map((question) =>
          question.id === questionId
            ? { ...question, mark: body.mark ?? mark, reason: body.reason ?? null }
            : question,
        ),
      };
    });
  }

  async function ask(text: string) {
    const trimmed = text.trim();
    if (!conversation || !trimmed || waiting) {
      return;
    }

    setError(null);
    setPending(trimmed);
    setWaiting(true);
    try {
      const response = await fetch(`/api/conversations/${conversation.id}/questions`, {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify({ text: trimmed }),
      });
      const body = (await response.json()) as HelpdeskQuestion & { error?: string };
      if (!response.ok) {
        setError(body.error ?? "Cevap oluşmadı.");
        return;
      }

      setPending(null);
      setConversation({
        ...conversation,
        questions: [...conversation.questions, { ...body, sources: body.sources ?? [], mark: body.mark ?? null, reason: body.reason ?? null }],
      });
    } catch {
      setError("Cevap oluşmadı.");
    } finally {
      setWaiting(false);
    }
  }

  if (!ready) {
    return <p className="hint">Yükleniyor</p>;
  }

  return (
    <HelpdeskScreen
      conversation={conversation}
      error={error}
      pending={pending}
      waiting={waiting}
      onIdentify={identify}
      onAsk={ask}
      onRate={rate}
    />
  );
}
