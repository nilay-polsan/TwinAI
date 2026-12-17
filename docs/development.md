# Development

Yerelde çalıştırma ve doğrulama. Kurallar `AGENTS.md`'de, doğrulama sözleşmesi `scripts/check`'tedir.

## Gereksinimler
- .NET SDK 10 (`global.json` sürümü), Node 24, Docker (entegrasyon testleri ve yerel veritabanı için).

## Doğrulama
```
./scripts/doctor          # makine bu adımları çalıştırabilir mi
./scripts/check --fast    # derleme, biçim, birim + mimari + bileşen testleri, tip, lint
./scripts/check           # fast + PostgreSQL entegrasyon testleri (Docker) + frontend build
./scripts/residue         # çalıştırmadan sonra artık süreç kalmadığını kanıtlar (--fast ile hızlı profil)
```
Fast ve full aynı seçiciyle bölünür: backend entegrasyon testleri `Category=Integration`, kalan her şey fast. Yeni bir testin hiçbir profilde açıkta kalmaması için backend'de `dotnet test TwinAI.sln --no-build --list-tests` toplamı, iki seçicinin toplamına eşit olmalıdır.

## Uygulamayı yerelde çalıştırma
**Tek komut:** `./scripts/dev` (Git Bash). `.env` yoksa `.env.example`'dan oluşturur, veritabanını başlatır, ön yüz paketi yoksa derler ve uygulamayı `http://localhost:5080` adresinde Development ortamında çalıştırır; giriş için `.env`'deki `TWIN_SEED_ADMIN_USERNAME` ve `TWIN_SEED_ADMIN_PASSWORD` kullanılır. `./scripts/dev --rebuild` ön yüzü yeniden derler. Ctrl+C uygulamayı durdurur, veritabanı ayakta kalır; `./scripts/dev stop` konteyneri kaldırır (veri hacmi silinmez). `.env` değerlerinde tırnak ve satır sonu yorumu kullanmayın (betik ve `docker compose` bunları farklı okur). Eskiden kopyalanmış bir `.env` içindeki yönetici şifresi aşağıdaki kuralı karşılamıyorsa hesap oluşmaz: `.env`'i güncelleyin.

Elle adımlar:
1. `.env.example` dosyasını `.env` olarak kopyalayıp değerleri doldurun (`.env` git'e girmez).
2. Veritabanı: `docker compose --env-file .env up -d db`.
3. Ortam değişkenlerini verin (bağlantı dizesi, `TWIN_SEED_ADMIN_USERNAME`, `TWIN_SEED_ADMIN_PASSWORD` en az 12 karakter, büyük harf, küçük harf ve rakam içermeli). `TWIN_SEED_ADMIN_*` verilmezse yönetici hesabı oluşmaz ve kimse giriş yapamaz.
4. Backend: `dotnet run --project src/Twin.Web --urls http://localhost:5080` (`Database__MigrateOnStartup=true` ile migration başlangıçta uygulanır).
5. Frontend geliştirme: `npm --prefix web install`, sonra `npm --prefix web run dev` (`/api` isteklerini 5080'e yönlendirir).
6. Tek paket: `npm --prefix web run build` çıktıyı `src/Twin.Web/wwwroot` altına yazar; Twin.Web bunu kendisi sunar.

Gizli değerler kaynak koda, spec'e veya sohbete yazılmaz; geliştirmede `dotnet user-secrets` kullanılabilir.

## Migration
`dotnet tool restore`, sonra `dotnet tool run dotnet-ef migrations add <Ad> --project src/Twin.Infrastructure --output-dir Persistence/Migrations`. Para sütunları `numeric(38,6)` olur (plan 0001 A-1).
