import { HelpdeskDesk } from "./helpdesk-desk";

export default function HomePage() {
  return (
    <div className="desk">
      <header className="hero">
        <Contours />
        <div className="hero-copy">
          <div className="brand">
            <img className="mark" src="/carbonit-mark.png" alt="" width={429} height={359} />
            <p className="display">
              Carbon<span>IT</span>
            </p>
          </div>
          <h1>Yardım Masası</h1>
          <p className="lead">
            CarbonIT'nin ne kapsadığını, ölçümün nasıl yürüdüğünü ve KOSGEB yeşil sanayi desteğini
            sorabilirsiniz. Cevap, bu konulardaki dokümanlardan yazılır.
          </p>
        </div>
      </header>
      <main>
        <HelpdeskDesk />
      </main>
    </div>
  );
}

function Contours() {
  return (
    <svg className="contours" aria-hidden="true" viewBox="0 0 1200 480" preserveAspectRatio="xMidYMid slice">
      <path d="M-20 300 C 160 250 240 360 420 310 S 700 180 860 240 S 1100 340 1240 260" />
      <path d="M-40 250 C 140 180 280 290 460 230 S 760 120 980 190 S 1160 280 1260 200" />
      <path d="M-20 360 C 180 320 300 420 500 370 S 820 250 1040 320 S 1180 390 1260 340" />
      <path d="M80 160 C 220 120 340 210 520 150 S 800 70 1000 130" />
    </svg>
  );
}
