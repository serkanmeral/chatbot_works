import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";
import { AdminScreen } from "./admin-screen";

afterEach(() => {
  cleanup();
});

const props = {
  rows: [],
  reactions: [],
  cell: null,
  questions: [],
  opening: false,
  from: "2026-11-01",
  to: "2026-11-30",
  keyUpdatedAt: null,
  card: null,
  error: null,
  onLogin: () => undefined,
  onRange: () => undefined,
  onOpen: () => undefined,
  onSaveKey: () => undefined,
  onApprove: () => undefined,
};

describe("AdminScreen", () => {
  it("shows the password form and hides the report without a session", () => {
    render(<AdminScreen {...props} signedIn={false} />);

    expect(screen.getByLabelText("Parola")).toBeTruthy();
    expect(screen.queryByRole("table")).toBeNull();
    expect(screen.queryByRole("button", { name: "Onayla" })).toBeNull();
  });

  it("shows the unapproved draft and an approve action", () => {
    render(
      <AdminScreen
        {...props}
        signedIn
        card={{
          approved: false,
          summary: "Destek oranı %70.",
          rate: "%70",
          limit: "7.000.000 TL",
          deadline: null,
        }}
      />,
    );

    expect(screen.getByText("Onay bekliyor")).toBeTruthy();
    expect(screen.getByText("Destek oranı: %70")).toBeTruthy();
    expect(screen.getByText("Son başvuru tarihi: Kaynakta yok")).toBeTruthy();
    expect(screen.getByRole("button", { name: "Onayla" })).toBeTruthy();
  });

  it("shows one row per topic and hides a topic with no questions", () => {
    const opened: Array<[string, string]> = [];
    render(
      <AdminScreen
        {...props}
        signedIn
        keyUpdatedAt="29.11.2026 16:40"
        onOpen={(topic, scope) => opened.push([topic, scope])}
        rows={[
          { topic: "ürün kapsamı", scope: "kaynaklı", count: 4 },
          { topic: "ürün kapsamı", scope: "kapsam dışı", count: 1 },
          { topic: "ölçüm süreci", scope: "kapsam dışı", count: 1 },
          { topic: "başvuru adımları", scope: "kaynaklı", count: 0 },
          { topic: "başvuru adımları", scope: "kapsam dışı", count: 0 },
        ]}
      />,
    );

    expect(screen.getByText("ürün kapsamı")).toBeTruthy();
    expect(screen.getByRole("button", { name: "4 kaynaklı" })).toBeTruthy();
    expect(screen.queryByText("başvuru adımları")).toBeNull();
    expect(screen.getByText("Bu aralıkta beğenilmeyen cevap yok.")).toBeTruthy();
    expect(screen.getByText("Kayıtlı. 29.11.2026 16:40")).toBeTruthy();
    expect(screen.queryByLabelText("Parola")).toBeNull();
    fireEvent.click(screen.getByRole("button", { name: "4 kaynaklı" }));
    expect(opened).toEqual([["ürün kapsamı", "kaynaklı"]]);
  });

  it("lists a disliked answer and keeps a liked one as a count", () => {
    render(
      <AdminScreen
        {...props}
        signedIn
        reactions={[
          {
            id: "q",
            name: "Deniz Kaya",
            company: "Örnek Sanayi",
            phone: "05320000000",
            email: "deniz@firma.test",
            question: "Firmayı tanıtır mısın?",
            topic: "diğer",
            scope: "kaynaklı",
            mark: "Beğenilmedi",
            reason: "Eksik kaldı",
            sources: "AnkaraBT, Tanıtım dokümanı",
            askedAt: "2026-11-29T18:00:00Z",
          },
          {
            id: "liked",
            name: "Ayşe",
            company: "Örnek Sanayi",
            phone: "05321111111",
            email: "ayse@firma.test",
            question: "Beğenilen soru",
            topic: "ürün kapsamı",
            scope: "kaynaklı",
            mark: "Beğenildi",
            reason: null,
            sources: "CarbonIT",
            askedAt: "2026-11-29T18:05:00Z",
          },
        ]}
      />,
    );

    const summary = screen.getByRole("list", { name: "İşaret özeti" });
    expect(summary.textContent).toContain("1 beğenildi");
    expect(summary.textContent).toContain("1 Eksik kaldı");
    const table = screen.getByRole("table", { name: "Beğenilmeyen cevaplar" });
    expect(table.textContent).toContain("Deniz Kaya");
    expect(table.textContent).toContain("Örnek Sanayi");
    expect(table.textContent).toContain("05320000000");
    expect(table.textContent).toContain("deniz@firma.test");
    expect(table.textContent).toContain("Firmayı tanıtır mısın?");
    expect(table.textContent).toContain("Eksik kaldı");
    expect(table.textContent).toContain("AnkaraBT, Tanıtım dokümanı");
    expect(table.textContent).not.toContain("Beğenilen soru");
  });

  it("shows the questions behind an open count", () => {
    render(
      <AdminScreen
        {...props}
        signedIn
        rows={[{ topic: "ürün kapsamı", scope: "kapsam dışı", count: 1 }]}
        cell={{ topic: "ürün kapsamı", scope: "kapsam dışı" }}
        questions={[
          {
            id: "q",
            name: "Deniz Kaya",
            company: "Örnek Sanayi",
            phone: "05320000000",
            email: "deniz@firma.test",
            question: "ISO nedir?",
            answer: "Bu masanın konusu CarbonIT ve karbon ölçümü için KOSGEB teşviğidir.",
            mark: null,
            reason: null,
            askedAt: "2026-11-29T18:00:00Z",
          },
        ]}
      />,
    );

    expect(screen.getByRole("button", { name: "1 kapsam dışı" }).getAttribute("aria-pressed")).toBe("true");
    expect(screen.getByText("Deniz Kaya · Örnek Sanayi · 05320000000 · deniz@firma.test")).toBeTruthy();
    expect(screen.getByText("ISO nedir?")).toBeTruthy();
    expect(screen.getByText("Bu masanın konusu CarbonIT ve karbon ölçümü için KOSGEB teşviğidir.")).toBeTruthy();
  });
});
