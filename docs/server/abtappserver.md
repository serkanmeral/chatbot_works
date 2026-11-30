# AbtAppServer kurulumu

30 Kasım 2026 sabahı. Makine `abtserver`, adres `192.168.1.249`. Erişim bilgisi `docs/server/access.md` içindedir. Bu dosyada parola yoktur.

MonitraNG aynı makinede duruyor. Projeleri `mng_apps` ve `mng_common`, dosyaları `/data/MonitraNG` altında. Kurulum o dizine, o volume’lara ve o ağlara yazmadı. 80 ve 443 portları `admin-nginx` konteynerinde kaldı.

## Ayrım

| | Yardım masası | MonitraNG |
| --- | --- | --- |
| Dizin | `/home/abt/carbonit-helpdesk` | `/data/MonitraNG` |
| Compose projesi | `chatbot-prod` | `mng_apps`, `mng_common` |
| Ağ | `chatbot-prod_default` | `mng_common_mng_network` |
| Volume | `chatbot_pg`, `chatbot_secrets`, `chatbot_caddy`, `chatbot_caddy_config` | `mng_*` |
| Yayın | `13080` HTTP, `13443` HTTPS eşlemesi | `80` ve `443` dahil mevcut portlar |

API, arayüz ve PostgreSQL host portu açmaz. Dışarıya Caddy çıkar. `SITE_ADDRESS` kap içinde `:80` olduğu için sayfa `http://192.168.1.249:13080` adresindedir. `13443` ileride TLS için durur; sertifika alınmadı.

Sağlık: `http://192.168.1.249:13080/health` açılışta `ok` döndü. Sayfa 200 döndü. MonitraNG konteynerlerinin çalışma süreleri kurulumdan sonra aynı kaldı. `ollama` kurulumdan önce de sağlıksızdı.

## Açılış

```bash
docker compose --env-file /home/abt/carbonit-helpdesk/deploy/compose.env -f /home/abt/carbonit-helpdesk/deploy/compose.prod.yml up -d
```

`compose.env` ve `.env` yalnız sunucudadır, izinleri `600`. Parola ve anahtar bu depoya yazılmaz. İmaj etiketleri `carbonit-helpdesk-api:2026.11.30` ve `carbonit-helpdesk-ui:2026.11.30`.

Veritabanı boş açılmıştı. 30 Kasım 2026 öğleden önce beş kayıt indekslendi: 36 parça, hepsinde vektör var. Teşvik kartı, daha önce onaylanan aynı cümleyle onaylandı. Aynı gün giriş kartı eklendi: yeni konuşma ad soyad, firma, telefon ve e-posta ister. Eski satırlarda bu üç alan boş kalır. Kaynak dosyaları `docs/resources.md` ile iki PDF olarak `/home/abt/carbonit-helpdesk/docs` içindedir.

Disk kurulumdan sonra `%94` dolu, boş alan yaklaşık `5,8 GB`. MonitraNG verisine dokunulmadan yeni imaj eklenmemeli.
