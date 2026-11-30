# CarbonIT Yardım Masası — Ürün ve Mimari

Bu dosya ürünün amacını, cevap kurallarını ve altyapı kararlarını tutar. Günlük iş takibi `docs/development_roadmap.md` üzerindedir. Testin nasıl koşulacağı `docs/test_roadmap.md` üzerindedir.

## 1. Amaç

AnkaraBT’nin karbon ölçüm ürünü CarbonIT’tir. KOSGEB, karbon ölçümü için araç alacak firmalara teşvik vermektedir. Firmalarla görüşülürken ürün ve teşvik anlatılır.

Yardım masası, firma temsilcisinin bu iki konudaki sorusunu yanıtlar. Cevap, AnkaraBT dokümanları ve verilen KOSGEB kaynaklarından kurulur. Soru kaydı tutulur; hangi konuda daha çok yardım istendiği buradan raporlanır.

İlk çalışma ortamı Docker Desktop’tır. Sunucuya aynı imajlar, farklı yapılandırmayla gider.

## 2. Cevap ve kayıt kuralları

- Cevap yalnızca `docs/resources.md` içindeki kayıtlardan ve onaylanmış teşvik kartından yazılır. Kaynak (doküman adı veya adres) cevapla birlikte gösterilir. Ürün sorusu `carbonit` kaydına, kurum kimliği `ankarabt` kaydına, oran ve tarih onaylı karta düşer.
- İndeks soruyu karşılamıyorsa model kendi bilgisinden cevap üretmez. Ekranda sabit bir kapsam dışı metin gösterilir: masanın konusu CarbonIT ve karbon ölçümü için KOSGEB teşviğidir.
- Kapsam dışı soru da kayda geçer.
- Sohbet, ad soyad, firma, telefon ve e-posta yazılmadan açılmaz. Bu bir hesap değildir; doğrulama postası gitmez ve yönetim yetkisi vermez.
- Her soru ayrı satırdır: ad, soru metni, zaman, kapsam (kaynaklı / kapsam dışı), konu etiketi, kullanılan kaynaklar, cevap metni. Ziyaretçi cevabı “Beğenildi” veya “Beğenilmedi” diye işaretleyebilir. Beğenmeme gerekçesi “Eksik kaldı”, “Kaynak uymadı” veya “Konu dışı sayıldı”dır. İşaret modeli yeniden eğitmez. Toplamlar ziyaretçiye gösterilmez.
- Konu etiketi kapalı listedendir: ürün kapsamı, ölçüm süreci, teşvik koşulları, destek oranı ve limit, başvuru adımları, kapsam dışı, diğer.
- Teşvik oranı, limit ve tarih, onaylanmamış serbest metinden okunmaz. Bu alanlar teşvik kartındadır; kart onaylanmadan bot bu sayıları kullanmaz.
- Bot firma adına teşvik uygunluğu hükmü vermez, başvuru doldurmaz, fiyat üretmez.

## 3. Bileşenler

| Bileşen | Görevi |
| --- | --- |
| Next.js (`src/ui`) | Ziyaretçi sohbeti (`/`) ve yönetim (`/admin`). Ayrı uygulama yok |
| .NET API (`src/backend`) | Clean Architecture. Arama, cevap, kapsam kararı, konu etiketi, kayıt, indeksleme |
| PostgreSQL 16 + pgvector | Konuşma, soru kaydı, teşvik kartı, belge parçası, vektör ve tam metin araması |
| Model API’si | Sohbet ve gömme. Repoda ve Compose’ta yok; anahtarla dış uç |
| Dosya volume’u | Özgün dokümanlar |
| Caddy | Sunucu provasında tek giriş ve TLS |

Tarayıcı yalnızca arayüzün adresine gider. Next.js, `/api` isteklerini .NET API’ye iletir. Oturum çerezi bu sayede tek kökene yazılır. Model anahtarı Next.js ortamına girmez.

İlk sürümde olmayanlar: OpenSearch, Redis, Ollama, MinIO, mesaj kuyruğu, ayrı rapor veritabanı, kurumsal SSO, Kubernetes. Kaynak sayısı çağrı arşivi ve çok sayıda firma dokümanına çıkarsa arama indeksi ayrıca değerlendirilir. Konuşma ve teşvik kartı o zaman da PostgreSQL’de kalır. Hız limiti public açılışta gerekirse Redis o zaman eklenir.

### Backend sınırı

- **Domain:** konuşma, mesaj, soru kaydı, kaynak, parça, teşvik kartı, konu etiketi. HTTP, dosya ve model yok.
- **Application:** adla konuşma açma, soru sorma, doküman indeksleme, KOSGEB sayfasını yenileme, yönetim girişi, konu raporu, model anahtarını güncelleme.
- **Infrastructure:** EF Core, PostgreSQL, sayfa çekme, dosya okuma, model istemcisi. API anahtarı yalnızca burada okunur.
- **Api:** HTTP uçları.

Şema göçü EF Core migrations ile yapılır.

### API anahtarı

Anahtar kaynak kodda, `docs/` altında ve Next.js ortamında durmaz. `NEXT_PUBLIC_` değişkenine konmaz. Loga ve soru kaydına yazılmaz. Kayıt sonrası yönetim ekranı değeri tekrar göstermez. Yalnızca “kayıtlı” ve son güncelleme zamanı görünür.

- İlk değer: repo kökündeki `.env` içinde `LLM_API_KEY`. Compose bu dosyayı yalnızca API konteynerine verir.
- Güncelleme: yönetim oturumu anahtarı API’ye yollar. API, değeri PostgreSQL’e yazmaz. Konteynerin kalıcı dosyasına yazar. Bu dosya ortam değişkeninin önüne geçer. İmaj yeniden derlenmez, konteyner yeniden kurulmaz.
- Örnek dosya: `.env.example`. Sohbet anahtarı, gömme anahtarı ve yönetim parolası boş durur. Sohbet adresi `https://api.anthropic.com/v1`, sohbet modeli `claude-sonnet-5-5`. Gömme adresi `https://api.voyageai.com/v1`, gömme modeli `voyage-4`.
- Sunucu: aynı adlar, sunucunun gizli ortamından API konteynerine enjekte edilir. İmajın içine gömülmez.

### Yönetim güvenliği

Sohbet ve yönetim aynı Next.js uygulamasındadır. Sohbet `/` altındadır. Yönetim `/admin` altındadır ve sohbet ekranından linklenmez. Ayrı bir yönetim uygulaması yoktur.

Güvenlik sınırı sayfanın gizlenmesi değildir. `/api/admin` altındaki her uç, yönetim oturumu olmadan reddedilir. Ziyaretçi adı bu oturumu açmaz.

- Tek operatör parolası `ADMIN_PASSWORD` olarak `.env` içindedir ve yalnızca API konteynerine gider. İlk sürümde kişi başı hesap yoktur.
- Giriş `POST /api/admin/session` ile yapılır. Karşılaştırma sabit sürelidir. Parola loga yazılmaz.
- Başarıda API, imzalı bir oturum çerezi yazar: `HttpOnly`, `SameSite=Lax`, ömür 8 saat. HTTPS’te `Secure` bayrağı da vardır. Yerel HTTP’de bu bayrak yoktur. Böylece localhost’ta çerez düşer.
- Çerez `localStorage` içine yazılmaz. Next.js onu okuyup ekrana basmaz.
- Beş hatalı denemeden sonra aynı istemci 15 dakika kilitlenir. Kilit tek API sürecinin belleğindedir. Bu, tek sunucu içindir.
- Yönetim parolası ekrandan değiştirilmez. Değişim `.env` ve API konteynerinin yeniden açılmasıyla olur. Sık değişen sır model anahtarıdır. O, ekrandan güncellenir.
- Yönetim işlemi kayda geçer: zaman ve işlem adı. Anahtarın veya parolanın değeri kayda girmez.

Kurumsal SSO bu sürümde yoktur. Operatör sayısı artarsa kişi başı hesap ayrı bir karardır. Oturum kuralı aynı kalır.

### Veri (kavramsal)

- `conversations` — ad, açılış zamanı
- `questions` — konuşma, soru metni, zaman, kapsam, konu etiketi, kullanılan kaynaklar, cevap, işaret, gerekçe
- `messages` — kullanıcı ve asistan metni (ekranda geçmiş için)
- `sources` — kod, tür (`tanitim`, `cagri`, `resmi_program`, `urun`, `kurum`), başlık, adres veya dosya, çekilme zamanı, içerik özeti
- `chunks` — kaynak, metin, vektör
- `incentive_cards` — program alanları (oran, limit, tarihler, kim başvurabilir), kaynak adresi, onay durumu

## 4. Depo düzeni

```text
Chatbot/
├── docs/
│   ├── main_roadmap.md
│   ├── development_roadmap.md
│   ├── test_roadmap.md
│   ├── deployment.md             ← sunucu, disk, yedek, önceki etiket
│   ├── resources.md              ← indeks kayıtları, anahtar yok
│   ├── eval/                     ← sahte tur, canlı altın küme, tur sonucu
│   ├── AnkaraBT KOSGEB Yeşil Sanayi Destek Tanıtım Dokümanı.pdf
│   └── Sanayide_Temiz_ve_Döngüsel_Ekonomi_Proje_Teklif_Çağrısı.pdf
├── src/
│   ├── backend/                  ← .NET çözümü: Domain, Application, Infrastructure, Api
│   ├── eval/                     ← canlı altın küme koşucusu
│   └── ui/                       ← Next.js
├── deploy/
│   ├── compose.yml               ← yerel Docker Desktop
│   ├── compose.prod.yml          ← sunucu profili
│   └── Caddyfile
├── .env.example
└── README.md
```

Yerel iskelette kod değişince imaj yeniden derlenir. Sunucuda aynı imajlar etiketle çekilir. Ayrıntı `docs/deployment.md` içindedir.

## 5. Kapanan kararlar

| Karar | Seçim |
| --- | --- |
| Ürün | CarbonIT ve ilgili KOSGEB teşviki için yardım masası |
| Backend | .NET, Clean Architecture |
| UI | Next.js |
| Veritabanı | PostgreSQL 16 + pgvector. Tam metin araması aynı tabloda. OpenSearch yok |
| Kaynaklar | `docs/resources.md`. İki eğitim PDF’i, KOSGEB program sayfası, carbonit.com.tr, ankarabt.com/tr |
| Model | Claude `claude-sonnet-5-5`, adres `https://api.anthropic.com/v1`. Anahtar yalnızca API konteynerinde |
| Gömme | Voyage `voyage-4`, adres `https://api.voyageai.com/v1`. Anahtar `LLM_EMBEDDING_API_KEY`. Sohbet anahtarından ayrıdır. Yönetim ekranı bu anahtarı değiştirmez |
| Ziyaretçi | Herkese açık link. Zorunlu ad soyad, firma, telefon ve e-posta. Hesap ve davet adımı yok. Yönetim yetkisi vermez |
| Yönetim | Aynı Next.js uygulamasında `/admin`. Ayrı uygulama yok |
| Yönetim girişi | Tek operatör parolası, `HttpOnly` oturum çerezi. Uçlar çerezsiz reddedilir |
| Rapor | Dönem bir kez seçilir. İşaret özeti, yalnız beğenilmeyen cevaplar, konu çubukları ve hücredeki soru listesi. Yönetim oturumuyla açılır. Bu hali 29 Kasım 2026 gecesi bırakıldı |
| Cevap işareti | Beğenildi veya Beğenilmedi. Beğenmeme üç gerekçeden birini ister |
| Karşılama | CarbonIT yaprak işareti. AnkaraBT adı ve sağlık satırı ziyaretçi sayfasında yok |
| Depo | `https://github.com/serkanmeral/chatbot_works.git`, dal `main`. `.env` repoda yok |
| Kart yenileme | Ekranda yenile düğmesi yok. Kaynak değişince kart yönetim oturumuyla yeniden kurulur. Özet değişirse onay düşer |
| Yerel ortam | Docker Desktop, Compose v2 |
| Sunucu | Aynı imajlar, tek sunucuda Compose. Caddy paketi D7’de prova edildi. Alan adı ve TLS gerçek sunucuda |

## 6. Henüz açık olanlar

Günlük sıra `development_roadmap.md` içindeki sonraki işler tablosundadır. Burada ürün kararı bekleyen konular durur.

| Konu | Neden gerekli |
| --- | --- |
| Anahtarın yenilenmesi | Mevcut anahtarla devam kararı verildi. Yenileme ileriye bırakıldı. Yeni değer yalnızca `.env` içine yazılır |

## 7. Sunucu

Taşıma, Faz D7’de prova edilen pakettir. Değişenler: alan adı ve TLS, gizli ortam değişkenleri, kalıcı disk, imajın `build` yerine etiketli `pull` edilmesi. Dil modeli sunucuda da dış API’dir. Geri alma, bir önceki imaj etiketine dönmektir. Alan adı ve TLS kararı 29 Kasım 2026’da ileriye bırakıldı.
