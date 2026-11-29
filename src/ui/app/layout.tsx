import type { Metadata } from "next";
import { DM_Sans, Syne } from "next/font/google";
import type { ReactNode } from "react";
import "./globals.css";

const ui = DM_Sans({
  subsets: ["latin", "latin-ext"],
  variable: "--font-ui",
});

const display = Syne({
  subsets: ["latin"],
  variable: "--font-display",
});

export const metadata: Metadata = {
  title: "CarbonIT Yardım Masası",
  description: "CarbonIT ve KOSGEB teşviki için yardım masası",
};

export default function RootLayout({ children }: { children: ReactNode }) {
  return (
    <html lang="tr" className={`${ui.variable} ${display.variable}`}>
      <body>{children}</body>
    </html>
  );
}
