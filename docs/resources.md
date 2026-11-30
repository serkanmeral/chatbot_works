# Kaynak kaydı

İndeks yalnızca bu listedeki kayıtları alır. `docs/` altındaki yol haritaları, test notları ve bu dosya indekse girmez. Verilen adresin alt sayfaları kendiliğinden eklenmez. Sayfa gövdesi kısa kalırsa, aynı adresteki modül betiğinden yalnızca standart cümleleri alınır. Başka bir siteye gidilmez.

Parçalar PostgreSQL içinde durur. Anlam araması pgvector, birebir terim araması aynı tablodaki tam metin alanıdır. OpenSearch bu sürümde yoktur.

Oran, üst limit ve son başvuru tarihi serbest metinden okunmaz. Bu alanlar teşvik kartındadır. Kart, resmi program sayfası ile 2026 çağrı PDF’inden çıkar ve onaylanmadan cevapta kullanılmaz. AnkaraBT tanıtım PDF’i veya kurum sayfası bu sayılarla çelişirse kart geçerlidir. 2023 mevzuatı 2026 çağrısıyla aynı kartta birleşmez.

## Kayıtlar

| Kod | Tür | Yer | Cevapta neyi söyler |
| --- | --- | --- | --- |
| `tanitim` | Eğitim anlatımı | `docs/AnkaraBT KOSGEB Yeşil Sanayi Destek Tanıtım Dokümanı.pdf` | Programın firmaya AnkaraBT tarafından anlatımı |
| `cagri-2026-01` | Çağrı | `docs/Sanayide_Temiz_ve_Döngüsel_Ekonomi_Proje_Teklif_Çağrısı.pdf` | 2026-01 çağrısının koşulları ve metni. Teşvik kartının ikinci kaynağı |
| `sektor-tablosu` | Çağrı eki | `docs/TAB.33.00.01_Uygun_Bulunmayan_Sektor_ve_Faaliyetler.pdf` | Dünya Bankası finansmanında uygun bulunmayan sektör ve faaliyet kodları |
| `degerlendirme-kriterleri` | Çağrı eki | `docs/TAB.33.00.02_Birinci_Asama_Degerlendirme_Kriterleri.pdf` | Birinci aşama puan göstergeleri |
| `proje-kontrol` | Çağrı eki | `docs/TAB.33.00.03_Proje_Kontrol_Tablosu.pdf` | Proje başvurusunun kontrol listesi |
| `kosgeb-yesil-sanayi` | Resmi program | https://kosgeb.gov.tr/site/tr/genel/destekdetay/9022/yesil-sanayi-destek-programi | Programın amacı, açık çağrı, destek unsurları. Teşvik kartının birinci kaynağı |
| `carbonit` | Ürün | https://carbonit.com.tr/ | Ürün kapsamı, standartlar, paket adları. Fiyat üretilmez |
| `ankarabt` | Kurum kimliği | https://www.ankarabt.com/tr/ | AnkaraBT’nin kim olduğu ve iletişim. Teşvik oranı ve CarbonIT kapsamı buradan cevaplanmaz |

Kayıt eklenince bu tabloya satır yazılır. İndeks, tabloda olmayan dosyayı veya adresi almaz.
