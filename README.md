# CarbonIT Yardım Masası

Firmaların CarbonIT ve ilgili KOSGEB teşviki hakkında sorularını, verilen kaynaklara dayanarak yanıtlayan sohbet uygulaması.

Ürün kararları `docs/main_roadmap.md`, iş takibi `docs/development_roadmap.md`, test kapıları `docs/test_roadmap.md` içindedir.

## Yerel çalıştırma

Docker Desktop açık olmalıdır.

```bash
docker compose -f deploy/compose.yml up --build
```

- Arayüz: http://localhost:13000
- API sağlık ucu: http://localhost:18080/health
- PostgreSQL: `localhost:15432`, veritabanı `helpdesk`, kullanıcı ve parola `helpdesk` (yalnızca yerel konteyner)

3000, 8080 ve 5432 bu makinede başka süreçlerde olduğu için yayın portları 13000, 18080 ve 15432 seçildi. Konteynerlerin kendi içinde API 8080, arayüz 3000, PostgreSQL 5432 dinler.

PostgreSQL verisi `chatbot_pg` volume’unda kalır. API, `docs` klasörünü salt okunur bağlar ve yalnızca `resources.md` kayıtlarını okur.

Kod değişince aynı komutla imaj yeniden derlenir.

Sohbet, ad yazılmadan açılmaz. Soru, bulunan parçadan cevaplanır ve kaynağıyla gösterilir. Parça yoksa sabit kapsam dışı metin döner. Sayfa yenilenince aynı soru ve cevap durur.

Yönetim ekranı http://localhost:13000/admin adresindedir ve sohbet sayfasından linklenmez. `ADMIN_PASSWORD` `.env` içine yazılır; boşken giriş kabul edilmez. Güncellenen model anahtarı `chatbot_secrets` volume’undaki dosyada durur ve ortam değişkeninin önüne geçer.

## API anahtarı

Anahtar arayüze verilmez. Kullanılacağı zaman repo kökünde `.env` oluşturun:

```bash
copy .env.example .env
```

`LLM_API_KEY` ve model adresini `.env` içine yazın. Gömme anahtarı `LLM_EMBEDDING_API_KEY` adıyla aynı dosyadadır ve sohbet anahtarından ayrıdır. Compose bu dosyayı yalnızca API servisine aktarır.

## Test

```bash
dotnet test src/backend/CarbonIT.Helpdesk.slnx
npm test --prefix src/ui
```

Bu komut model API’sine çıkmaz ve anahtar istemez.

Sunucu profili `deploy/compose.prod.yml` dosyasındadır. Açılış, disk, yedek ve önceki etikete dönüş `docs/deployment.md` içindedir.
