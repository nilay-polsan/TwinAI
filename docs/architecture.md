# Architecture

> Bootstrap 2026-11-26 röportajıyla dolduruldu. Verilen kararı anlatır, dileği değil.

## System overview
POLSAN Digital Twin, Sandık'ın finansal yapısının sanal kopyasıdır. Yöneticiler parametreleri
(aidat, üye sayısı, getiri, enflasyon, giderler) değiştirip 1/3/5/10 yıllık **varsayıma dayalı
projeksiyonlar** üretir, senaryoları kaydeder ve karşılaştırır. Mimari stili **modüler monolit**:
tek deploy birimi (ASP.NET Core, derlenmiş React arayüzünü statik dosya olarak sunar), içeride
katmanlı ve derleme zamanında zorlanan bağımlılık yönü. Gerekçe: küçük ekip, tek dağıtım, ama
hesaplama motorunun UI ve veritabanından bağımsız ve test edilebilir kalması ([ADR 0001](decisions/0001-stack-and-modular-monolith.md)).

**Stack:** .NET 10 / ASP.NET Core · EF Core + Npgsql · PostgreSQL · React + TypeScript (strict) + Vite ·
Tailwind · React Three Fiber · Framer Motion · Recharts. Kesin sürümler `docs/conventions.md`'de sabitlenir.

## Modules / components and ownership

| Module | Single responsibility | Owns |
|---|---|---|
| `Twin.Domain` | Varlıklar ve değer nesneleri (Senaryo, Parametre Kümesi, Projeksiyon) | Domain tipleri ve değişmezleri |
| `Twin.Simulation` | Saf hesaplama motoru: parametre → aylık adımlarla projeksiyon (`Result<T>` döner) | Tüm finansal formüller |
| `Twin.Application` | Use-case'ler: senaryo kaydet/oku, karşılaştır, rapor üret, AI asistan orkestrasyonu | İş akışları, arayüz (port) tanımları |
| `Twin.Infrastructure` | EF Core, PostgreSQL, sentetik veri tohumlama, AI sağlayıcı uyarlayıcıları | Kalıcılık, dış sistem bağlantıları |
| `Twin.Web` | ASP.NET Core API, kimlik doğrulama, DI kompozisyon kökü, statik frontend sunumu | HTTP sözleşmesi |
| `web/` (React) | Sunum: dashboard, 3D ikiz, formlar, grafikler. **Hesap yapmaz** | Yalnızca görünüm durumu |

## Communication rules
- Bağımlılık yönü: `Web → Application → (Simulation, Domain)`; `Infrastructure → Application, Domain`
  (portları uygular). Kompozisyon kökü (`Twin.Web`) DI kaydı için `Infrastructure`'a başvurur.
- Frontend yalnızca HTTP API ile konuşur. Parasal değerler API'de **string** taşınır.
- AI asistan sayı üretmez: motoru (Application üzerinden) çalıştırır ve çıktısını yorumlar; araç erişimi salt okunurdur. Sağlayıcı portu (`IAssistantClient`) `Twin.Application`'dadır, uyarlayıcısı `Twin.Infrastructure`'dadır (şimdilik çevrimdışı `fake`); yanıtın sayı denetimi `Application`'da yapılır (spec 0009, ADR 0003). Karşılaştırma soruları için ayrı bir port vardır (`IComparisonAssistantClient`, spec 0016): aynı `fake` uyarlayıcı ikisini de uygular, sağlayıcıya yalnızca etiketler ve sayılar gider, referansa göre fark motorun karşılaştırma işlevinden gelir.
- Gerçek veri kaynakları `Application`'daki port arayüzleriyle bağlanır (API bağlantı noktaları); sentetik sağlayıcı ilk uygulamadır.

## Forbidden dependencies (make them testable)
1. `Twin.Simulation` hiçbir projeye bağımlı değildir: web, EF Core, veritabanı, HTTP, saat (`DateTime.Now`), rastgelelik yok.
2. `Twin.Domain` yalnızca kendine (BCL) bağımlıdır.
3. `Twin.Infrastructure`'a yalnızca `Twin.Web` başvurur; başka proje referans almaz.
4. Frontend finansal hesap yapmaz; gösterim dışında sayıyı yeniden üretmez.
5. Hesaplama sonuçları yalnızca `Twin.Simulation`'dan gelir (AI asistan dahil).

Bu kurallar proje referanslarıyla derleme zamanında, ek olarak bir mimari testle (NetArchTest) zorlanır.

## Deliberately out of scope
- Mikroservisler, mesaj kuyruğu, olay tabanlı iletişim.
- Gerçek POLSAN verisi ve kurumsal SSO (gerçek veri entegrasyonuyla ayrı spec ve ADR).
- Yükümlülükler (üyelere ödemeler, tazminat) ve aidat dışı gelir kalemleri.
- Kişisel (bireysel üye) verisi: yalnızca toplu veri.
- E2E tarayıcı testleri (bkz. `docs/testing.md`).
