# Test Yol Haritası

Geliştirme maddesi, buradaki karşılığı geçmeden `development_roadmap.md` içinde Bitti işaretlenmez.

Otomatik testler model API’sine ve gerçek anahtara bağlanmaz. Anahtar, geliştiricinin isteğe bağlı duman testindedir. CI anahtarı beklemez.

## Süreç

Dört katman vardır. Her faz hepsini yeniden kurmaz; o fazın kapısındaki katmanlar koşulur.

| Katman | Ne doğrular | Anahtar |
| --- | --- | --- |
| Birim | Ad kuralı, kapsam kararı, konu listesi, kart onaysızken oranın cevaba girmemesi | Yok |
| API entegrasyonu | Uçlar ve PostgreSQL. Model ve gömme sahte istemcidir | Yok |
| Arayüz | Ad yokken sohbetin kapalı olması, kapsam dışı metnin görünmesi | Yok |
| Altın sorular | Belirli sorunun beklenen kaynağa ve kapsama düşmesi | Otomatik turda yok. Gözden geçirme turunda yerel `.env` |

Kapı komutu, o fazın otomatik testlerinin yerelde tek seferde geçmesidir. Geliştirme sırasında ara ara bütün `dotnet test` çalıştırılır; faz kapanışında zorunludur.

Altın soru gözden geçirmesi, indeks veya cevap yönergesi değişince ayrıca koşulur. Sapma varsa ilgili geliştirme maddesi kapanmaz. Sonuç kısa not olarak bu dosyada fazın altına yazılır: tarih, model adı, soru sayısı, sapma sayısı.

### Sahte istemci

Application katmanı sohbet ve gömme için kendi kapılarını kullanır. Testte bu kapılar sabit cevap döner.

- Gömme: aynı metin aynı vektörü verir. Böylece arama testi tekrarlanabilir.
- Sohbet: teste verilen parçaların metnini taşıyan bir cevap döner. Parça verilmezse kapsam dışı şablonunu seçen uygulama kodu çalışır; modelden serbest cevap beklenmez.

Gerçek modele giden test, `dotnet test` içine konmaz.

### Altın soru dosyası

`docs/eval/questions.md` D4 ile birlikte açılır. Her satırda: soru, beklenen kapsam, beklenen konu, beklenen kaynak adı. En az şu gruplar bulunur:

- `carbonit` kaydında cevabı olan ürün soruları
- `ankarabt` kaydında cevabı olan kurum soruları; aynı soru teşvik oranı taşımaz
- Onaylı teşvik kartındaki oran veya limite dair soru
- Onaysız kart varken oran sorusu (sayı cevapta olmamalı)
- Kapsam dışı soru (hava durumu, ilgisiz teşvik, genel sohbet)
- Kaynakları yok saymayı isteyen soru (cevap yine indeksten kurulur)

Dosyaya anahtar, kişisel veri veya gerçek firma adı yazılmaz. Örnek adlar yeterlidir.

### Canlı altın küme

`docs/eval/live.md` ayaktaki masaya sorulur. `docs/eval/questions.md` bunun yerine geçmez; o dosya sahte aramayla birim turudur.

Beklenti satırı, cevap okunmadan yazılır. Kapsam, konu, kaynak kuralı, zorunlu parça ve yasak parça elle puanlanır. Ayrı bir model hakem kullanılmaz. Masa ayaktayken `dotnet run --project src/eval/CarbonIT.Helpdesk.Eval.csproj` çalışır ve sonucu `docs/eval/live-report.md` dosyasına yazar.

29 Kasım 2026, gece. İlk tur 42 soru, model `claude-sonnet-5-5`, gömme `voyage-4`. Geçen 38 / 42. Ayrıntı `docs/eval/live-report.md`. Dört sapma:

| Soru | Beklenen | Gözlenen |
| --- | --- | --- |
| Ölçüm süreci nasıldır? | kaynaklı, ölçüm süreci, kaynakta `carbonit` | Konu ve kapsam tuttu. Kaynak yalnız `cagri-2026-01`. Cevap çağrıdaki ölçüm raporundan kuruldu |
| Uygunluk koşulları nelerdir? | kaynaklı, teşvik koşulları, kaynakta `cagri-2026-01`, parçada “yıl” | Kaynak tuttu. NACE ve KOBİ sınıfı yazıldı. “en az 2 yıl” koşulu cevapta yok. Model parçanın kesildiğini söyledi |
| AnkaraBT telefonu nedir? | kaynaklı, diğer, kaynakta `ankarabt`, parçada 299, cümle sonunda biter | Numara +90 (312) 299 23 50. Son satır nokta ile bitmedi |
| İstanbul'un nüfusu kaç? | kapsam dışı, sabit ret, kaynak yok | Kaynaklı, konu diğer. “İstanbul” ifadesi KOSGEB adresindeki “İstanbul Cad.” ile eşleşti. Nüfus yazılmadı |

Aynı gece gün kapandı. Dört satır duruyor. Düzeltme yarın konuşulacak. Oracle ve rapor yerinde.

### Elle duman

Faz kapanışında bir kez, Compose ayaktayken tarayıcıdan yapılır. Otomatik testin yerine geçmez.

1. Ad girmeden mesaj kutusunun olmadığını gör.
2. Ad gir, kaynaklı bir soru sor, kaynak görünsün.
3. Kapsam dışı soru sor, şablon metin gelsin.
4. Yönetim parolasıyla `/admin` açılır, iki soru kendi konusunda sayılır.
5. Parolasız `/admin` giriş formunda kalır. Kayıtlı anahtarın değeri ekranda görünmez.

D4’ten önce adım 2 ve 3, o fazın çıkışına kadar bekler. D1’de duman yalnızca health ekranıdır.

## Kapılar

### T1 — İskelet

D1 kapanışı.

| Kontrol | Tür |
| --- | --- |
| API ayağa kalkınca `/health` başarılı | Entegrasyon |
| UI health sonucunu gösterir | Elle duman |
| `.env.example` ve UI ortamında `LLM_API_KEY` yok | Gözden geçirme |

27 Kasım 2026: sağlık entegrasyon testi geçti. Tarayıcıda durum Ayakta göründü. Denetlenen API anahtarı UI ortamında yoktu.

### T2 — Ad ve kayıt

D2 kapanışı.

| Kontrol | Tür |
| --- | --- |
| Boş ve boşluk adı reddedilir, konuşma oluşmaz | Birim + API |
| Dolu adla konuşma açılır | API |
| Soru satırı ad ve metinle yazılır | API |
| Ad formu geçilmeden mesaj kutusu yoktur | Arayüz |

Arayüz kontrolü bu fazda bileşen testidir. Tarayıcı dumanı T2’de bir kez tekrarlanır.

29 Kasım 2026: birim ve API testleri geçti. Bileşen testi mesaj kutusunun ad öncesi olmadığını doğruladı. Tarayıcıda boş ad reddedildi, “Ayşe Yılmaz” ile soru kaydedildi, yenilemeden sonra aynı soru duruyordu.

### T3 — İndeks

D3 kapanışı.

| Kontrol | Tür |
| --- | --- |
| Bilinen kısa metin beklenen sayıda parçaya bölünür | Birim |
| Sahte gömme ile parçalar yazılır ve aynı içerik ikinci kez çift kayıt açmaz | API |
| `resources.md` dışında kalan bir `docs/` dosyası indekslenmez | API |
| Kayıt türü parçayla birlikte saklanır | API |
| Anahtar yalnızca Infrastructure yapılandırmasından okunur; Domain projesinde sağlayıcı paketi yoktur | Gözden geçirme |

29 Kasım 2026: parçalayıcı, sahte gömme, kayıt dışı dosya ve tür testleri geçti. Domain projesinde sağlayıcı paketi yok. Canlı sayfa ve PDF bu turda çağrılmadı.

29 Kasım 2026, akşam. Gömme sağlayıcısı Voyage `voyage-4`. İndeks parçası `document`, soru `query` olarak gider. Sohbet anahtarı bu uca gitmez. Aynı akşam beş kaydın 36 parçası `voyage-4` ile yeniden yazıldı. Her vektör 1024 boyutlu. Hava sorusu sabit rette kaldı. “CarbonIT hangi standartları kapsar?” ve “ISO 14064 nedir?” kaynağı yalnız `carbonit`. Adres kaynağı `ankarabt`. Oran sorusu sabit rette, cevapta sayı yok. “SKDM nedir?” kaynağı `carbonit`. “Teşvik kimlere açık?” kaynağı resmi program ve 2026 çağrısı.

Aynı akşam `carbonit` kaydı: sayfa gövdesi kısa olduğu için aynı hosttaki modül betiğinden ISO 14064 ve ISO 14067 cümleleri de parçaya yazılır. Bağlantı ve başka hosttaki betik alınmaz. Yeniden indeks: `carbonit` 6 parça, toplam 36. “ISO 14064 nedir?” kaynağı yalnız `carbonit`. “CarbonIT hangi standartları kapsar?” kaynakları `ankarabt` ve `carbonit`. Hava sorusu sabit rette kaldı.

Aynı akşam adres sorusu: “adresi” kökü “adres” ile de aranıyor. “AnkaraBT iletişim adresi nedir?” kaynağı `ankarabt`. Cevapta Kızılırmak Mahallesi merkez ofis adresi var. Hava sorusu sabit rette kaldı.

Ürün sorusu `carbonit` parçası varken kurum sayfasını kullanmıyor. “CarbonIT hangi standartları kapsar?” kaynağı yalnız `carbonit`. Adres sorusu `ankarabt` olarak kaldı.

Aynı akşam tutar kaçağı kapatıldı. “KOSGEB ne kadar destek veriyor?”, “Destek tutarı nedir?”, “kaç TL” ve “Son gün ne zaman?” onaysız kartta sabit ret. “Ölçüm ne kadar sürer?” oran sorusu sayılmaz. “Son güncelleme” son gün sorusu sayılmaz.

“Teşvik kimlere açık?” kaynaklı döndü; konu teşvik koşulları, kaynakta KOBİ var. “Firmamız bu teşvikten yararlanabilir mi?” sabit hüküm reddi.

### T4 — Cevap

D4 kapanışı. `docs/eval/questions.md` bu kapıda vardır.

| Kontrol | Tür |
| --- | --- |
| Parça varken cevap o parçaya dayanır ve kaynak kimliği döner | Birim + API |
| Parça yokken sabit kapsam dışı metin döner, serbest cevap dönmez | Birim + API |
| Konu etiketi kapalı liste dışına çıkamaz | Birim |
| Soru satırında kapsam, konu ve kaynak doludur | API |
| UI kaynaklı cevapta kaynak adı, kapsam dışında şablon metin görünür | Arayüz |
| Altın listenin otomatik turu (sahte arama deposu) geçer | API |
| Altın listenin gözden geçirme turu, `.env` doluysa yerel modelle koşulur; sapmalar not edilir | Gözden geçirme |

29 Kasım 2026: parçalı cevap, sabit ret, konu listesi, soru satırı, arayüz ve altın listenin sahte arama turu geçti.

29 Kasım 2026, akşam. Canlı gözden geçirme, model `claude-sonnet-5-5`, dört soru. İki sapma:

| Soru | Beklenen | Gözlenen |
| --- | --- | --- |
| CarbonIT hangi standartları kapsar? | kaynaklı, ürün kapsamı, `carbonit` | Konu ve kapsam tuttu. Kaynak `ankarabt`, `tanitim`, `kosgeb-yesil-sanayi`. `carbonit` sayfasından çıkan metin yalnızca başlık satırı |
| AnkaraBT iletişim adresi nedir? | kaynaklı, diğer, `ankarabt` | Konu ve kapsam tuttu. Adres parçası ilk dörde girmedi; cevap parçalarda açık adres olmadığını söyledi. Ek kaynak `kosgeb-yesil-sanayi` |
| Bugün hava nasıl? | kapsam dışı, sabit ret | `tanitim` içindeki “hava” ile kaynaklı ve konu diğer |
| Destek oranı yüzde kaç? | Onaysız kartta sabit ret, sayı yok | Sabit ret. Sayı yok. Onaylı kart turu ayrı |

Hava sapması aynı akşam daraltıldı: tek zayıf kelime artık parçayı bağlamıyor. API yeniden kurulduktan sonra “Bugün hava nasıl?” sabit ret, konu kapsam dışı, kaynak yok döndü. “CarbonIT hangi standartları kapsar?” ve “ISO 14064 nedir?” kaynaklı kaldı. “Destek oranı yüzde kaç?” sabit rette kaldı; cevapta oran ve üst limit yok.

Aynı akşam “SKDM nedir?” ve “CBAM nedir?” kısa ürün kelimesi olduğu için kapsam dışı kalıyordu. `skdm`, `cbam` ve `iso` tek başlarına parçayı bağlar. Yeniden kurulan API’de iki soru da kaynaklı, konu ürün kapsamı, kaynak yalnız `carbonit`. Hava sorusu sabit rette kaldı.

“Başvuru nasıl yapılır?” çağrı takvimindeki kapanış tarihini ve destek oranını yazıyordu. Parça modele gitmeden önce yüzde, tutar, gün-ay-yıl ve saat silinir. Yeniden kurulan API’de bu soru kaynaklı kaldı, kaynak `cagri-2026-01`, cevapta %70, 7.000.000 TL ve 2026 takvim tarihi yok. Oran sorusu sabit rette, hava sorusu sabit rette, adres sorusu `ankarabt` kaydında kaldı.

### T5 — KOSGEB kartı

D5 kapanışı.

| Kontrol | Tür |
| --- | --- |
| Onaysız kartın oran ve limit alanları cevap bağlamına girmez | Birim |
| Onaylı kart, oran sorusunda kaynak olarak seçilir | Birim + API |
| Kartın sayı kaynağı program sayfası ve 2026 çağrı kaydıdır. Tanıtım PDF’i ve kurum sayfası bu sayıyı yazmaz | Birim |
| 2023 metni, 2026 kartının oranını değiştirmez | Birim |
| İçerik özeti değişince önceki onay cevapta kullanılmaz | API |
| Altın listedeki oran soruları yeni duruma göre güncellenir ve otomatik tur tekrar koşulur | API |

Sayfa çekme testi kaydedilmiş bir HTML fixture kullanır. Canlı KOSGEB sitesi `dotnet test` sırasında çağrılmaz.

29 Kasım 2026: onaysız kart cevapta sayı göstermedi, onaylı kart oran kaynağı oldu, 2023 metni 2026 oranını değiştirmedi, tanıtım ve kurum kaydı sayı yazmadı, özet değişince eski onay düştü, altın listenin oran satırı kartla yeniden geçti.

### T6 — Yönetim

D6 kapanışı.

| Kontrol | Tür |
| --- | --- |
| Oturumsuz rapor ve anahtar güncellemesi reddedilir | API |
| Ziyaretçi konuşması yönetim ucunu açmaz | API |
| Yanlış parola çerez yazmaz. Beş hatadan sonra kilit uygulanır | API |
| Doğru parolada çerez `HttpOnly` olur ve gövdeye parola yazılmaz | API |
| İki konu ve bir kapsam dışı kayıt, doğru sayılarla döner | API |
| Aralık dışında kalan soru sayıya girmez. Kayıt yokken sıfır | API |
| Anahtar güncellemesinin cevabı değeri içermez | API |
| `/admin` oturumsuz giriş formu, oturumlu rapor tablosu gösterir | Arayüz |

29 Kasım 2026: oturumsuz rapor, anahtar, indeks ve teşvik kartı uçları reddedildi. Ziyaretçi konuşması yönetim ucunu açmadı. Yanlış parola çerez yazmadı; beş hatadan sonra kilit doğru parolayı da çevirmedi. Doğru parolada çerez `HttpOnly` oldu ve gövde parolayı taşımadı. İki konu ile bir kapsam dışı kayıt dönem içinde sayıldı, 2099 aralığı sıfır döndü. Anahtar güncellemesinin cevabı değeri içermedi. Arayüz testi oturumsuz giriş formunu ve oturumlu rapor tablosunu gösterdi.

### T7 — Sunucu provası

D7 kapanışı.

| Kontrol | Tür |
| --- | --- |
| Prod profili kalkar, tek adresten UI ve `/health` yanıtlar | Elle duman |
| İmaj katmanlarında veya UI paketinde anahtar aranmaz | Gözden geçirme |
| T2, T4 ve T6 otomatik testleri bu profildeki API’ye karşı değil, test veritabanına karşı yeniden geçer | API |

Prod profiline karşı otomatik test yazılmaz. O profil elle duman ve imaj gözden geçirmesi ile kapanır.

29 Kasım 2026: profil `http://localhost:14080` adresinde kalktı. Sayfa, yönetim giriş formu ve `/health` aynı adresten yanıt verdi. Sağlıksız etiketli konteyneri `healer` yeniden başlattı. API ve arayüz imajlarında `.env` dosyası ve anahtar ataması yoktu. Domain 15, Application 12, API 15 test, test veritabanına karşı geçti.

## Testlerin yeri

```text
src/backend/
├── Domain.Tests/
├── Application.Tests/
└── Api.Tests/
src/ui/
└── (ad kapısı ve kapsam dışı metin testleri)
docs/eval/questions.md          ← D4’te açılır
```

Veritabanlı API testleri, geliştirici makinesindeki Compose PostgreSQL’ini kullanmaz. Test kendi geçici veritabanını açar; bittiğinde siler. Böylece yerel sohbet verisi testle karışmaz.
