import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";

afterEach(() => {
  cleanup();
});
import { HelpdeskScreen } from "./helpdesk-screen";

describe("HelpdeskScreen", () => {
  it("does not show the message box before a name is accepted", () => {
    render(
      <HelpdeskScreen
        conversation={null}
        error={null}
        onIdentify={() => undefined}
        onAsk={() => undefined}
        onRate={() => undefined}
      />,
    );

    expect(screen.getByRole("textbox", { name: "Adınız Soyadınız" })).toBeTruthy();
    expect(screen.getByRole("textbox", { name: "Firma Adı" })).toBeTruthy();
    expect(screen.getByRole("textbox", { name: "İletişim Numarası" })).toBeTruthy();
    expect(screen.getByRole("textbox", { name: "Eposta Adresiniz" })).toBeTruthy();
    expect(screen.queryByRole("textbox", { name: "Sorunuz" })).toBeNull();
    expect(screen.queryByRole("heading", { name: "KOSGEB Yeşil Sanayi Destek Programı - Bilgilendirme Aracı" })).toBeNull();
    expect(document.querySelector('a[href="/admin"]')).toBeNull();
  });

  it("sends the four fields together", () => {
    const seen: Array<{ name: string; company: string; phone: string; email: string }> = [];
    render(
      <HelpdeskScreen
        conversation={null}
        error={null}
        onIdentify={(card) => seen.push(card)}
        onAsk={() => undefined}
        onRate={() => undefined}
      />,
    );

    fireEvent.change(screen.getByRole("textbox", { name: "Adınız Soyadınız" }), { target: { value: "Ayşe Yılmaz" } });
    fireEvent.change(screen.getByRole("textbox", { name: "Firma Adı" }), { target: { value: "Örnek Sanayi" } });
    fireEvent.change(screen.getByRole("textbox", { name: "İletişim Numarası" }), { target: { value: "05320000000" } });
    fireEvent.change(screen.getByRole("textbox", { name: "Eposta Adresiniz" }), { target: { value: "ayse@firma.test" } });
    fireEvent.click(screen.getByRole("button", { name: "Devam" }));

    expect(seen).toEqual([
      { name: "Ayşe Yılmaz", company: "Örnek Sanayi", phone: "05320000000", email: "ayse@firma.test" },
    ]);
  });

  it("shows the source name on a grounded answer", () => {
    render(
      <HelpdeskScreen
        conversation={{
          id: "1",
          name: "Ayşe",
          company: "Örnek Sanayi",
          phone: "05320000000",
          email: "ornek@firma.test",
          questions: [
            {
              id: "q",
              name: "Ayşe",
              text: "ISO 14064 var mı?",
              askedAt: "2026-11-29T00:00:00Z",
              topic: "ürün kapsamı",
              scope: "kaynaklı",
              answer: "**ISO 14064** ve ISO 14067 kapsamındadır.",
              sources: [{ code: "carbonit", title: "CarbonIT" }],
              mark: null,
              reason: null,
            },
          ],
        }}
        error={null}
        onIdentify={() => undefined}
        onAsk={() => undefined}
        onRate={() => undefined}
      />,
    );

    expect(screen.getByText("ISO 14064").tagName).toBe("STRONG");
    expect(screen.getByText(/ve ISO 14067 kapsamındadır/)).toBeTruthy();
    expect(screen.getByRole("heading", { name: "KOSGEB Yeşil Sanayi Destek Programı - Bilgilendirme Aracı" })).toBeTruthy();
    expect(screen.getByText("Lütfen sormak istediğiniz soruları ilgili alana yazıp enter a basınız")).toBeTruthy();
    expect(screen.getByText("Ayşe · Örnek Sanayi")).toBeTruthy();
    expect(screen.getByRole("list", { name: "Kaynak" })).toBeTruthy();
    expect(screen.getByText("CarbonIT")).toBeTruthy();
  });

  it("shows the fixed text for an out of scope question", () => {
    const refusal = "Bu masanın konusu CarbonIT ve karbon ölçümü için KOSGEB teşviğidir.";
    render(
      <HelpdeskScreen
        conversation={{
          id: "1",
          name: "Ayşe",
          company: "Örnek Sanayi",
          phone: "05320000000",
          email: "ornek@firma.test",
          questions: [
            {
              id: "q",
              name: "Ayşe",
              text: "Bugün hava nasıl?",
              askedAt: "2026-11-29T00:00:00Z",
              topic: "kapsam dışı",
              scope: "kapsam dışı",
              answer: refusal,
              sources: [],
              mark: null,
              reason: null,
            },
          ],
        }}
        error={null}
        onIdentify={() => undefined}
        onAsk={() => undefined}
        onRate={() => undefined}
      />,
    );

    expect(screen.getByText(refusal).className).toContain("out-of-scope");
    expect(screen.queryByRole("list", { name: "Kaynak" })).toBeNull();
    expect(screen.getByRole("button", { name: "Beğenildi" })).toBeTruthy();
    expect(screen.queryByRole("group", { name: "Gerekçe" })).toBeNull();
  });

  it("asks for a reason after a dislike and keeps a chosen like pressed", () => {
    const rated: Array<[string, string, string | null]> = [];
    render(
      <HelpdeskScreen
        conversation={{
          id: "1",
          name: "Ayşe",
          company: "Örnek Sanayi",
          phone: "05320000000",
          email: "ornek@firma.test",
          questions: [
            {
              id: "q",
              name: "Ayşe",
              text: "ISO 14064 var mı?",
              askedAt: "2026-11-29T00:00:00Z",
              topic: "ürün kapsamı",
              scope: "kaynaklı",
              answer: "ISO 14064 kapsamındadır.",
              sources: [{ code: "carbonit", title: "CarbonIT" }],
              mark: "Beğenildi",
              reason: null,
            },
          ],
        }}
        error={null}
        onIdentify={() => undefined}
        onAsk={() => undefined}
        onRate={(questionId, mark, reason) => {
          rated.push([questionId, mark, reason]);
        }}
      />,
    );

    const liked = screen.getByRole("button", { name: "Beğenildi" });
    expect(liked.getAttribute("aria-pressed")).toBe("true");
    expect(liked.querySelector("svg")).toBeTruthy();
    expect(screen.getByRole("button", { name: "Beğenilmedi" }).querySelector("svg")).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Beğenilmedi" }));
    fireEvent.click(screen.getByRole("button", { name: "Eksik kaldı" }));
    expect(rated).toEqual([["q", "Beğenilmedi", "Eksik kaldı"]]);
  });

  it("shows the question and a waiting line before the answer arrives", () => {
    render(
      <HelpdeskScreen
        conversation={{ id: "1", name: "Ayşe", company: "Örnek Sanayi", phone: "05320000000", email: "ornek@firma.test", questions: [] }}
        error={null}
        pending="ISO 14064 nedir?"
        waiting
        onIdentify={() => undefined}
        onAsk={() => undefined}
        onRate={() => undefined}
      />,
    );

    expect(screen.getByText("ISO 14064 nedir?")).toBeTruthy();
    expect(screen.getByRole("status").textContent).toBe("Cevap yazılıyor");
    expect((screen.getByRole("button", { name: "Gönder" }) as HTMLButtonElement).disabled).toBe(true);
  });

  it("keeps the question and shows the failure when the answer does not arrive", () => {
    render(
      <HelpdeskScreen
        conversation={{ id: "1", name: "Ayşe", company: "Örnek Sanayi", phone: "05320000000", email: "ornek@firma.test", questions: [] }}
        error="Cevap oluşmadı."
        pending="ISO 14064 nedir?"
        waiting={false}
        onIdentify={() => undefined}
        onAsk={() => undefined}
        onRate={() => undefined}
      />,
    );

    expect(screen.getByText("ISO 14064 nedir?")).toBeTruthy();
    expect(screen.getByRole("status").textContent).toBe("Cevap oluşmadı.");
    expect((screen.getByRole("button", { name: "Gönder" }) as HTMLButtonElement).disabled).toBe(false);
  });

  it("sends the question when enter is pressed", () => {
    const asked: string[] = [];
    render(
      <HelpdeskScreen
        conversation={{ id: "1", name: "Ayşe", company: "Örnek Sanayi", phone: "05320000000", email: "ornek@firma.test", questions: [] }}
        error={null}
        onIdentify={() => undefined}
        onAsk={(text) => asked.push(text)}
        onRate={() => undefined}
      />,
    );

    const box = screen.getByRole("textbox", { name: "Sorunuz" });
    fireEvent.change(box, { target: { value: "Destek oranı yüzde kaç?" } });
    fireEvent.keyDown(box, { key: "Enter" });
    expect(asked).toEqual(["Destek oranı yüzde kaç?"]);
  });
});
