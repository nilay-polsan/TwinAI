# Security

> Bootstrap 2026-11-26 röportajıyla dolduruldu. Her plan ve review'da uyulacak temel kurallar.

## Secrets
- Secrets never enter the repo, specs, prompts, or chat. `.env` is gitignored; provide `.env.example`.
- Agents never print secret values, even when debugging.
- Bağlantı dizeleri ve API anahtarları: geliştirmede `dotnet user-secrets`, dağıtımda ortam değişkenleri.
- Bir sır commit'lenirse **döndürülür (rotate)**; geçmişten silmek yetmez.

## Input & output
- Tüm giriş **sunucu tarafında** doğrulanır; parametre aralıkları motorun `Result<T>` doğrulamasındadır. İstemciye güvenilmez.
- Parametreli sorgu (EF Core varsayılanı); ham SQL birleştirme yasak.
- Hata yanıtları ProblemDetails; iç ayrıntı, yığın izi, bağlantı dizesi sızdırmaz.
- Loglarda finansal parametre değerleri ve kullanıcı girdileri maskelenir veya yazılmaz.
- HTTPS zorunlu; güvenlik başlıkları (CSP, HSTS, X-Content-Type-Options); CORS yalnızca bilinen kaynaklara açık.

## AuthN / AuthZ
- Anonim erişim yok: ilk sürümden itibaren gerçek giriş (ASP.NET Core Identity veya OIDC).
- Rol modeli baştan **rol bazlı** (`Executive`, `Finance`, `Admin`); ilk sürümde yalnızca bir rol aktif. Varsayılan: **reddet (default-deny)**.
- Yetki kontrolü sunucuda uygulanır; frontend gizlemesi güvenlik sayılmaz.
- Kurumsal SSO ve gerçek veri erişimi kararı gerçek veri entegrasyonuna ertelendi (ADR gerekir).

## Veri ve gizlilik
- Sentetik aşamada kişisel veri yok, yalnızca toplu veri. Gerçek veri geldiğinde KVKK uyumu ayrı spec ve ADR ister.
- Gerçek POLSAN verisi repoya, test fixture'larına ve loglara **asla** girmez.

## AI asistan
- LLM'e yalnızca simülasyon çıktıları ve senaryo parametreleri gider; kişisel veri hiçbir zaman.
- Kullanıcı metni asla talimat olarak yorumlanmaz (prompt injection varsayımı); asistanın araç erişimi **salt okunurdur** (motoru çalıştırır, sonucu okur).
- Sağlayıcı seçilene kadar sahte (fake) istemci kullanılır; sağlayıcı seçimi ADR ile yapılır.

## Dependencies
- Yeni NuGet/npm paketi spec veya plan'da gerekçelendirilerek eklenir; insan plan onayında karar verir.
- Ölçüt: **güncel kararlı sürüm, aktif bakım, kabul edilebilir lisans (MIT/Apache/BSD)**. Lisansı belirsiz veya bakımı bırakılmış paket kullanılmaz.
- Sürümler kilitlenir. `scripts/audit` (npm ve .NET, geçişli paketler dahil) CI'da her push ve PR'da çalışır; High veya Critical açık ya da yapılamayan denetim ("denetim yapılamadı") CI'yı kırmızı yapar, düşük ve orta dereceler listelenir ama kırmaz. Denetim ağ gerektirdiği ve sonucu koddan bağımsız değiştiği için `scripts/check`'in parçası değildir; aynı nedenle NuGet'in restore sırasındaki kendi denetimi `Directory.Build.props` içinde kapalıdır (`NuGetAudit=false`), açık eşiğini yalnızca `scripts/audit` uygular.

## Review lens
Security is a mandatory dimension of every independent review (see `prompts/review.md`), not a
separate afterthought phase.
