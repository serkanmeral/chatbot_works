# Sunucu

Yerel masa `deploy/compose.yml` ile çalışır. Sunucu profili `deploy/compose.prod.yml` dosyasındadır. Aynı API ve arayüz imajları kullanılır. Dışarıya tek adres açılır: Caddy, `/health` isteğini API’ye, diğer istekleri arayüze bırakır. Tarayıcı API portuna gitmez.

Yerel profil ile sunucu profili `chatbot_pg` ve `chatbot_secrets` volume’larını paylaşır. İkisi aynı anda açılmaz. Bu makinede volume’lar yerel profil adına açıldığı için Compose bir uyarı yazar; disk yine bağlanır. Sunucuda volume’u profil kendisi açar.

AbtAppServer üzerindeki ilk kurulum MonitraNG’den ayrıdır. Dizin, port ve doğrulama `docs/server/abtappserver.md` içindedir. Alan adı ve TLS hâlâ açıktır.

## Gizli ortam

Değerler imaja yazılmaz. Repo kökündeki `.env` yalnız API konteynerine verilir. İçinde `LLM_API_KEY`, `LLM_BASE_URL`, `LLM_CHAT_MODEL`, `LLM_EMBEDDING_API_KEY`, `LLM_EMBEDDING_BASE_URL`, `LLM_EMBEDDING_MODEL` ve `ADMIN_PASSWORD` durur. Gömme anahtarı sohbet anahtarından ayrıdır ve `chatbot_secrets` dosyasına yazılmaz.

`POSTGRES_PASSWORD` Compose komutunun ortamındadır. Bağlantı cümlesi bu değerle kurulur. Parola imajda ve bu dosyada yoktur.

Güncellenen model anahtarı `chatbot_secrets` volume’ündeki dosyaya yazılır ve `.env` değerinin önüne geçer.

## Disk

| Volume | İçerik |
| --- | --- |
| `chatbot_pg` | PostgreSQL verisi |
| `chatbot_secrets` | Model anahtarı dosyası |
| `chatbot_caddy` | Sertifika ve Caddy verisi |
| `chatbot_caddy_config` | Caddy çalışma ayarı |

Kaynaklar `docs` klasöründen `/sources` yoluna salt okunur bağlanır. Kayıt listesi `docs/resources.md` dosyasıdır.

## İmaj

Sunucuda imaj derlenmez. Etiket çekilir.

```bash
docker tag chatbot-api:latest carbonit-helpdesk-api:2026.11.29
docker tag chatbot-ui:latest carbonit-helpdesk-ui:2026.11.29
```

Kayıt defterine gönderilecek adlar `HELPDESK_API_IMAGE` ve `HELPDESK_UI_IMAGE` ile verilir. Boş kalırsa yerel etiketler `carbonit-helpdesk-api:local` ve `carbonit-helpdesk-ui:local` kullanılır.

## Açılış

Alan adı ve TLS için `SITE_ADDRESS` alan adıdır. Caddy sertifikayı 80 ve 443 üzerinden alır. Yerel provada `SITE_ADDRESS` boş kalır; Caddy 80 portunda düz HTTP dinler.

```bash
docker compose -f deploy/compose.prod.yml up -d
```

Bu makinede 80 ve 443 doluysa yayın portları değiştirilir:

```bash
$env:POSTGRES_PASSWORD = "<yerel volume parolası>"
$env:PUBLIC_HTTP_PORT = "14080"
$env:PUBLIC_HTTPS_PORT = "14443"
docker compose -f deploy/compose.prod.yml up -d
```

Tek adres `http://localhost:14080/` sayfayı, `http://localhost:14080/health` sağlık ucunu verir.

## Sağlık

API, arayüz, PostgreSQL ve Caddy sağlık kontrolü taşır. Süreç düşünce `restart: unless-stopped` konteyneri yeniden açar. Kontrol sağlıksız olursa `healer` servisi, `chatbot.heal=true` etiketli konteyneri yeniden başlatır. Bu servis Docker soketini yalnız bu etiket için kullanır.

## Yedek

Veritabanı:

```bash
docker compose -f deploy/compose.prod.yml exec -T postgres pg_dump -U helpdesk -d helpdesk > yedek.sql
```

Geri yükleme, boş bir veritabanına aynı dosyadan yapılır:

```bash
Get-Content yedek.sql | docker compose -f deploy/compose.prod.yml exec -T postgres psql -U helpdesk -d helpdesk
```

`chatbot_secrets` volume’u ve `docs` klasörü ayrıca kopyalanır. Anahtar dosyasının içeriği yedek notuna yazılmaz.

## Önceki etikete dönüş

```bash
$env:HELPDESK_API_IMAGE = "carbonit-helpdesk-api:onceki"
$env:HELPDESK_UI_IMAGE = "carbonit-helpdesk-ui:onceki"
docker compose -f deploy/compose.prod.yml up -d
```

Uygulama bir önceki imaja döner. Şema geri alınmaz. Yeni göçle uyumsuz bir imaja dönülecekse önce `chatbot_pg` yedeği geri yüklenir.
