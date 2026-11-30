# Geliştirme Yol Haritası

İş takibi bu dosyadandır. Ürün kuralları `docs/main_roadmap.md`, test kapısı `docs/test_roadmap.md` içindedir.

Bir madde, test yol haritasındaki karşılığı geçmeden **Bitti** olmaz. Durumlar: Bekliyor, Devam ediyor, Bitti.

Sıra yukarıdan aşağıdır. Bir fazın çıkış kriteri sağlanmadan sonrakine geçilmez.

## Şu an

30 Kasım 2026, sabah. AbtAppServer üzerinde yardım masası MonitraNG’den ayrı açıldı: `http://192.168.1.249:13080`. Ayrıntı `docs/server/abtappserver.md`. Aynı sabah indeks kuruldu: 36 parça, vektörler dolu, teşvik kartı onaylı. Alan adı ve TLS hâlâ bekliyor. Dört altın küme sapması da bekliyor.

29 Kasım 2026, gece kapanışı. D0–D7 kapandı. Yerel masa `http://localhost:13000` adresinde ayakta. API `http://localhost:18080`. Sohbet Claude `claude-sonnet-5-5` ile gidiyor; anahtar `.env` içinde ve API konteynerinde. Sohbet anahtarının yenilenmesi ileriye bırakıldı; mevcut anahtarla devam ediliyor. Masa herkese açık linktir. Giriş için ad soyad, firma, telefon ve e-posta gerekir. Davet adımı yoktur.

Beş kayıt indekslendi: `ankarabt` 4, `cagri-2026-01` 16, `carbonit` 6, `kosgeb-yesil-sanayi` 7, `tanitim` 3 parça. Toplam 36 parça. Her parçanın vektörü Voyage `voyage-4`, boyut 1024. Teşvik kartı onaylı. Oran, limit ve tarih bu karttan cevaplanır: destek oranı %70, üst limit 7.000.000 TL, ön başvuru 9 Aralık 2026 saat 23:59:59, proje başvurusu 31 Ocak 2027 saat 23:59:59. Kaynak metni değişip kart yenilenirse eski onay düşer. Yönetim ekranına yenile düğmesi yok. Kart yeniden onaylanmayacak; onay zaten verilmiş durumda.

Bugün kapananlar, ayrı faz açılmadan duruyor. Uzun cevaplar 4096 belirteçle cümle sonunda bitiyor. Ziyaretçi cevabı beğenebiliyor; beğenmeme gerekçesi “Eksik kaldı”, “Kaynak uymadı” veya “Konu dışı sayıldı”. Yönetim raporu dönem, işaret özeti, yalnız beğenilmeyen tablo, konu çubukları ve hücre açılışıyla kaldı; bu haliyle şimdilik duruyor. Ziyaretçi sayfası CarbonIT yaprak işaretini kullanıyor. AnkaraBT adı ve sağlık satırı ziyaretçi sayfasından kalktı. Karşılama cümlesi: “CarbonIT'nin ne kapsadığını, ölçümün nasıl yürüdüğünü ve KOSGEB yeşil sanayi desteğini sorabilirsiniz. Cevap, bu konulardaki dokümanlardan yazılır.”

Canlı altın küme ilk kez koştu: 42 soru, 38 geçti. Dört sapma `test_roadmap.md` içindeki canlı altın küme bölümünde ve `docs/eval/live-report.md` dosyasında. Oracle `docs/eval/live.md`. Koşucu `src/eval`. Düzeltme kodu yazılmadı. Yarının ilk işi bu dört satır.

Uzak depo `https://github.com/serkanmeral/chatbot_works.git`, dal `main`, gönderilen commit `6bbb7a2`. Bu kapanış notu o committen sonra yazıldı. `.env` repoda yok.

## Sonraki işler

Sıra yukarıdan aşağıdır. Bir madde, karşılığı doğrulanmadan Bitti olmaz.

| Sıra | İş | Durum |
| --- | --- | --- |
| 1 | Altın listenin dört satırını canlı indekste ve Claude ile gözden geçir. Sapmayı `test_roadmap.md` altına yaz | Bitti |
| 2 | Zayıf tek kelime eşleşmesi kapsam dışı soruyu kaynaklı yapmasın. Hava sorusu sabit ret metnine dönsün | Bitti |
| 3 | Gömme sağlayıcısı Voyage `voyage-4`. Anahtar `LLM_EMBEDDING_API_KEY` gelince indeks yeniden kurulsun; metin parçaları vektörle değiştirilsin | Bitti |
| 4 | Teşvik kartı taslağı insan gözüyle onaylansın. Onaydan önce oran, limit ve tarih cevapta yok | Bitti |
| 5 | Masayı kim açacak: herkese açık link mi, yalnızca davet edilen firma mı | Bitti |
| 6 | Anahtar yenileme. Mevcut anahtarla devam kararı verildi. Yeni değer gelirse yalnızca `.env` içine yazılır, sohbete yapıştırılmaz. Ardından API konteyneri yeniden açılır | Bekliyor |
| 7 | Gerçek sunucu: alan adı, TLS, gizli ortam. Paket D7’de prova edildi. Alan adı kararı ileriye bırakıldı | Bekliyor |
| 8 | Canlı altın kümenin dört sapması. Ölçüm sürecinde `carbonit` kaynağı, uygunlukta “en az 2 yıl”, telefon cevabının cümle sonu, “İstanbul'un nüfusu kaç?” sorusunun sabit rette kalması. Yarın buradan konuşulacak. Kod yazılmadı | Bekliyor |

## D0 — Ürün kararlarının yazılması

| Madde | Durum |
| --- | --- |
| Amaç, cevap kuralı, bileşenler ve anahtar yeri `main_roadmap.md` içinde | Bitti |
| Geliştirme takibi bu dosyada | Bitti |
| Test takibi `test_roadmap.md` içinde | Bitti |

## D1 — İskelet

Çıkış: Docker Desktop’ta API `/health` döner, Next.js bu durumu gösterir, PostgreSQL volume’da kalır, anahtar örneği boş durur.

| Madde | Durum |
| --- | --- |
| `src/backend` çözüm iskeleti: Domain, Application, Infrastructure, Api | Bitti |
| `src/ui` Next.js iskeleti | Bitti |
| `deploy/compose.yml`: pgvector imajı, API, UI. Volume: `chatbot_pg`, `chatbot_docs` | Bitti |
| `.gitignore` ve `.env.example` (`LLM_API_KEY` boş). Compose anahtarı yalnızca API’ye verir | Bitti |
| `GET /health` | Bitti |
| Kök `README.md`: ayağa kaldırma adımları | Bitti |

Test kapısı: T1. 27 Kasım 2026’da geçti. Sağlık testi yeşil, arayüzde API durumu Ayakta, `LLM_API_KEY` yalnızca API konteynerinde.

## D2 — Ad kapısı ve soru kaydı

Çıkış: Ad yokken sohbet açılamaz. Ad kabul edilince konuşma oluşur. Yazılan soru, cevap modeli olmadan da satır olarak durur.

| Madde | Durum |
| --- | --- |
| Konuşma yalnızca dolu ad ile açılır | Bitti |
| Soru satırı: ad, metin, zaman. Konu ve kapsam alanları şemada durur, bu fazda boş kalabilir | Bitti |
| EF Core göçü | Bitti |
| Next.js: ad formu geçilmeden mesaj kutusu yok | Bitti |
| Sayfa yenilenince aynı konuşmanın soruları geri gelir | Bitti |

Test kapısı: T2. 29 Kasım 2026’da geçti. Boş ad reddedildi, soru adıyla kayda geçti, sayfa yenilenince aynı soru duruyordu.

## D3 — Doküman indeksi

Çıkış: `docs/resources.md` içindeki iki PDF ile `carbonit` ve `ankarabt` sayfaları parçalanır. Parçalar pgvector ve tam metin alanıyla PostgreSQL’de durur. OpenSearch yoktur. Kayıt listesinde olmayan dosya indekslenmez. Aynı içerik ikinci kez çift kayıt açmaz.

| Madde | Durum |
| --- | --- |
| Kaynak ve parça tabloları: vektör, tam metin, tür (`tanitim`, `cagri`, `resmi_program`, `urun`, `kurum`) | Bitti |
| İndeksleyici yalnızca `resources.md` kayıtlarını okur | Bitti |
| PDF metin çıkarma ve parçalama | Bitti |
| Kayıtlı adresin kendisi çekilir; alt sayfa eklenmez | Bitti |
| Gömme istemcisi Infrastructure’da; testte sahte istemci | Bitti |
| Aynı içerik ikinci kez indekslenince çift kayıt oluşmaz | Bitti |

Test kapısı: T3. 29 Kasım 2026’da geçti. `POST /api/index` ve `GET /api/sources` bu fazda oturum istemez. D6 bu uçları yönetim çerezine bağlar. Aynı akşam canlı indeks beş kaydı tam metinle yazdı. Gömme modeli boş olduğu için vektör sütunu boş kaldı.

## D4 — Kaynaklı cevap

Çıkış: Soru indeksten cevaplanır, kaynak gösterilir. Örtüşme yoksa sabit kapsam dışı metin döner. Konu etiketi kapalı listeden yazılır. Soru satırı kapsam, konu ve kaynaklarla dolar.

| Madde | Durum |
| --- | --- |
| Arama: soruya en yakın parçalar | Bitti |
| Cevap yalnızca bulunan parçalardan kurulur | Bitti |
| Kapsam dışı şablon metni | Bitti |
| Konu etiketi: ürün kapsamı, ölçüm süreci, teşvik koşulları, destek oranı ve limit, başvuru adımları, kapsam dışı, diğer | Bitti |
| UI: cevap ve kaynak; kapsam dışı metin ayrı görünür | Bitti |
| Model hatasında kullanıcıya genel mesaj, ayrıntı logda. Anahtar logda yok | Bitti |

Test kapısı: T4. 29 Kasım 2026’da otomatik tur geçti. Altın liste `docs/eval/questions.md`. Aynı akşam dört satır canlı gözden geçirildi. Tek zayıf kelime parçayı bağlamıyor; hava sorusu sabit rette. Kalan sapma kaynak sırası ve boş `carbonit` sayfası. Oran, limit ve tarih onaylı kartı bekler.

## D5 — Teşvik kartı

Çıkış: Kart taslağı `kosgeb-yesil-sanayi` sayfası ile `cagri-2026-01` PDF’inden kurulur. Onaysız kartın oran, limit ve tarih alanları cevaba girmez. 2023 mevzuatı bu kartın sayısını değiştirmez. `tanitim` ve `ankarabt` kayıtları kartın sayı kaynağı değildir.

| Madde | Durum |
| --- | --- |
| İki kaynaktan kart taslağı, çekilme zamanı ve içerik özeti | Bitti |
| Onay durumu. Onaysız kart cevap bağlamına girmez | Bitti |
| Onaylı kart, destek oranı ve limit sorularında kaynak olarak kullanılır | Bitti |
| İçerik değişince eski onay kendiliğinden yeni sayıyı taşımaz | Bitti |

Test kapısı: T5. 29 Kasım 2026’da geçti. `POST /api/incentive-card` ve onay ucu bu fazda oturum istemez. D6 bu uçları yönetim çerezine bağlar. Canlı taslak onaylanmadan cevapta sayı yoktur.

## D6 — Yönetim ekranı

Çıkış: `/admin`, oturum olmadan rapor ve anahtar göstermez. Oturumla konu raporu açılır. Model anahtarı güncellenir, cevapta değer dönmez. Ziyaretçi adı yönetim ucunu açmaz.

| Madde | Durum |
| --- | --- |
| `POST /api/admin/session`. Beş hatada 15 dakika kilit. Çerez `HttpOnly`, 8 saat. `POST /api/index`, `GET /api/sources` ve teşvik kartı uçları bu çerezi ister | Bitti |
| Next.js `/api` isteklerini API’ye iletir. Tarayıcı API adresine doğrudan gitmez | Bitti |
| Rapor ucu: konu, kapsam, dönem. Oturumsuz istek reddedilir. Boş dönemde sıfır | Bitti |
| `/admin` sohbetten linklenmez. Oturum yokken giriş formu, oturum varken rapor tablosu | Bitti |
| Anahtar güncellemesi kalıcı dosyaya yazılır, ortam değişkeninin önüne geçer. Ekranda yalnız “kayıtlı” ve zaman | Bitti |
| Yönetim işlemi zaman ve adla kayda geçer. Parola ve anahtar yazılmaz | Bitti |

Test kapısı: T6. 29 Kasım 2026’da geçti. `ADMIN_PASSWORD` yalnız API konteynerindedir. Değer `.env` içine yazılır, repoya girmez. Boşken giriş kabul edilmez.

## D7 — Sunucu provası

Çıkış: Prod Compose profili tek adresten UI ve API yayınlar. Anahtar imajda değildir. PostgreSQL yedeği yazılıdır.

| Madde | Durum |
| --- | --- |
| `deploy/compose.prod.yml` ve Caddy | Bitti |
| Sağlık kontrolü başarısız konteyneri yeniden başlatır | Bitti |
| `docs/deployment.md`: env, disk, yedek, önceki etikete dönüş | Bitti |

Test kapısı: T7. 29 Kasım 2026’da geçti. Profil `http://localhost:14080` adresinden sayfayı ve `/health` ucunu verdi. API ve arayüz imajlarında anahtar ataması yok. Otomatik testler test veritabanına karşı geçti.

## Çalışma biçimi

- Günlük geliştirmede UI ve API hot-reload olur. PostgreSQL Compose’ta kalır.
- Model çağrısı geliştirme makinesinde `.env` doluysa yapılır. Test süreci anahtarsız da biter (`test_roadmap.md`).
- Madde bitince bu tabloda durum **Bitti** yapılır ve tarih satırı fazın altına eklenir.
