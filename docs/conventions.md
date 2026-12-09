# Conventions

> Bootstrap 2026-11-26 röportajıyla dolduruldu. Yalnızca gerçek kurallar: her biri araçla zorlanır veya review'da kontrol edilir.

## Language
- Chat language (interviews, sessions): **Turkish**
- Document language (docs/, specs, plans, ADRs, review and verify reports): **Turkish**
- Always English (protocol, not prose): ANEW core files, template headings and field labels,
  `Status:` values (Draft / Approved / In progress / Shipped), `Approved by / on:`, `Source:`.
- Code identifiers, branch names, commit messages: **English**. Kullanıcıya görünen arayüz metinleri **Türkçe**
  ve i18n anahtarlarıyla tutulur (metin kodun içine gömülmez).
- Agent messages (handoff summaries, refusals, `Next:` lines): chat language; command names, file
  paths and protocol fields verbatim.

## Language & framework versions
Sürümler walking skeleton'ın BUILD adımında, 2026-12-01'de paket kaynaklarından sorgulanan güncel kararlı sürümlere sabitlendi (hafızadan numara yazılmadı). Kaynak: `global.json`, `Directory.Packages.props`, `web/package.json` (tam sürüm) ve `packages.lock.json` / `package-lock.json`.
- Backend: .NET SDK 10.0.404 (`global.json`), ASP.NET Core 10, EF Core 10.0.15, Npgsql.EntityFrameworkCore.PostgreSQL 10.0.4, `dotnet-ef` 10.0.15 (yerel araç, `dotnet-tools.json`).
- Test çalıştırıcı: xUnit 2.9.3 (VSTest, `Category` trait'i ile `--filter`), NetArchTest.Rules 1.3.2, Testcontainers.PostgreSql 4.17.0, Microsoft.AspNetCore.Mvc.Testing 10.0.15.
- Frontend: Node 24, React 19.3.1, TypeScript 6.0.3 (strict), Vite 8.4.0, Tailwind CSS 4.3.5, react-router-dom 7.18.7, Vitest 5.1.2, ESLint 10 + typescript-eslint, Prettier. Üç boyutlu ikiz, animasyon ve grafik kütüphaneleri (React Three Fiber, Framer Motion, Recharts) ilgili spec'te eklenir.
- Veritabanı: PostgreSQL 17 (yerelde Docker; testlerde Testcontainers `postgres:17-alpine`).
- Arayüz metinleri `web/src/lib/tr.ts` içinde tek yerde toplanır; çok dilli destek gerekene kadar ayrı bir i18n kütüphanesi yoktur.
- Kilit dosyaları commit'lenir: `package-lock.json`, `packages.lock.json`.

## Naming
- C#: .NET standardı — PascalCase tip ve metotlar, `_camelCase` özel alanlar, `I` ön ekli arayüzler, `Async` son ekli metotlar.
- TS/React: bileşenler PascalCase, hook'lar `use…`, dosya adı bileşenle aynı; API sözleşme tipleri tek yerde.
- Parametre ve sonuç adları **birimli**: `MonthlyDuesTry`, `AnnualReturnRate`.
- Domain terimleri `docs/domain.md` sözlüğüyle birebir (Aidat → `Dues`, Sandık → `Fund`, Fon büyüklüğü → `FundSize`).

## Error handling
- Hesaplama motoru beklenen hatalarda (geçersiz parametre, sınır dışı değer) **exception fırlatmaz**, `Result<T>` döner. Exception yalnızca programlama hatası içindir.
- API hataları **RFC 7807 ProblemDetails**; doğrulama hataları alan bazlıdır.
- Boş `catch` yasak: hata loglanıp yeniden fırlatılır veya anlamlı sonuca çevrilir.
- Kullanıcıya gösterilen hata mesajları Türkçe; loglar İngilizce. Hata gövdesi iç ayrıntı, yığın izi veya sır sızdırmaz.

## Data rules
- Para: C# `decimal`; veritabanında `numeric(38,6)` (motorun üretebildiği en fazla ondalık basamak 6'dır; kayıtta yuvarlama yapılmaz, plan 0001 A-1). Başlangıç fonu ve aylık aidat en çok 1.000.000.000.000 TRY (plan 0001 A-5; daha büyük tutarlar sütundan okunamaz). Yuvarlama yalnızca gösterimde; gerektiğinde `MidpointRounding.ToEven`.
- Oranlar `decimal` oran biçiminde (%20 → `0.20`); yüzde yalnızca arayüzde.
- Sunucu pozitif sayıda işaret kabul etmez: `+` ile başlayan değer ("sayı değil") reddedilir; `-` ayrıştırılır ve aralık hatası verir (spec 0008). Arayüz yazılan `+`'yı göndermeden önce atar.
- Zaman: hesaplamada **ay indeksi** (0, 1, 2…); `DateTime.Now`/rastgelelik motorda yok, başlangıç tarihi dışarıdan verilir. Veritabanında UTC.
- Senaryo girdileri değişmez kayıttır (BR-6). Veri kaynağı alanı (`Synthetic`/`Real`) zorunludur.
- API'de parasal değerler **string** taşınır; frontend gösterim dışında hesap yapmaz.

## Known traps
- `Math.Pow`/`Exp`/`Log` `double` döner; bileşik getiride sessizce hassasiyet kaybı olur — üstel hesabı `decimal` ile yap, `double`'a dönüşme.
- BR-1 taraması (`tests/Twin.Architecture.Tests`; Simulation, Domain, Application kaynağı) ifade türlerini derleyiciyle çözer: `var`, `using static`, takma ad ya da başka dosyadaki üye üzerinden gelen `float`/`double` de testi kırar; türü içinde `float`/`double` taşıyan ifade (dizi, genel tür, demet, `Func<decimal, double>` gibi yöntem grubu türü) da kırar; çözülemeyen bir ad ya da üye ve her derleme hatası da kırar (sessizce yeşil sayılmaz; tek istisna `[GeneratedRegex]` ile doldurulan kısmi yöntem).
- JSON'da `decimal` → JS `number` hassasiyet bozar — parasal değeri string taşı.
- EF Core `decimal` varsayılan sütun tipi yetersiz — her `decimal` özelliğine `numeric(38,6)` açıkça ver.
- Npgsql `timestamptz` yalnızca `Kind=Utc` kabul eder — kayıt zamanlarını UTC yaz.
- React Three Fiber geometri/materyal/texture'ı elle dispose edilmezse bellek sızar — sayfa geçişinde canvas unmount et, dispose et.
- Vite dev sunucusu ile ASP.NET Core ayrı çalışır (CORS/proxy), üretimde statik sunum — ortam farkını tek yerde yapılandır.
- Recharts çok veri noktasında yavaşlar (10 yıl × 12 ay × çok senaryo) — varsayılan yıllık özet, aylık detay isteğe bağlı.
- Windows'ta `scripts/*` satır sonu bozulursa sh çalışmaz — `.gitattributes` LF'yi zorlar, bozma.
- csproj `ProjectReference` yolları Windows ayracıyla (`..\Twin.Domain\...`) yazılır; Linux'ta `Path.GetFileNameWithoutExtension` ters bölüyü ayraç saymaz — yolu okuyan her kod önce `\` → `/` çevirmeli (`RepoLayout.ProjectNameOf`). Yerelde yeşil, Linux CI'da kırmızı olur.

## Enforced by tooling
Walking skeleton'la devreye girecek (`scripts/check.conf`, planlanan adımlar):
- C#: derleyici uyarıları hata, analyzer'lar, `dotnet format --verify-no-changes`.
- TS: `tsc --noEmit`, ESLint, Prettier.
- Mimari sınırlar: derleme zamanı proje referansları + NetArchTest.
