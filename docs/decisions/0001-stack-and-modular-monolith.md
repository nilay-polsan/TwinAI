# ADR 0001 — Stack ve modüler monolit mimari

- Status: Accepted
- Date: 2026-11-26

## Context
POLSAN Digital Twin, yöneticilerin finansal senaryoları denediği bir karar destek sistemidir.
Hesaplamaların doğruluğu kritiktir (yanlış sayı yanlış karar). Ekip küçük, tek dağıtım birimi tercih ediliyor.
Gerçek veriye erişim şimdilik yok; sistem sentetik veriyle başlayıp sonra gerçek kaynaklara bağlanacak.

## Decision
Modüler monolit: backend **ASP.NET Core (.NET 10)**, frontend **React + TypeScript (Vite)**, veritabanı
**PostgreSQL**. Hesaplama motoru ayrı, saf bir sınıf kütüphanesidir (`Twin.Simulation`, `decimal`).

## Consequences
- (+) Tek dağıtım, basit operasyon; `decimal` ile yerleşik hassas para aritmetiği; motor UI ve DB'siz test edilebilir.
- (+) Katman sınırları derleme zamanında ve mimari testle korunur; ileride modül çıkarmak mümkün.
- (−) Frontend ve backend iki toolchain (npm + dotnet); geliştirmede iki sunucu (CORS/proxy).
- (−) Next.js'in sunucu tarafı render'ı yok; gerekmediği varsayıldı.

## Alternatives considered
- **Python FastAPI backend:** AI/veri bilimi ekosistemi güçlü, ama ekip .NET tercih etti; `decimal` ve tek dil yığını .NET'te yeterli.
- **Next.js:** SSR ihtiyacı yok; Vite + statik sunum daha sade.
- **Mikroservis:** küçük ekip ve tek ürün için gereksiz karmaşıklık.

## Revisit triggers
- Motor başka bir ürün/serviste yeniden kullanılacaksa (ayrı servis).
- Ekip veya yük büyüyüp bağımsız ölçekleme gerekirse.
- SEO/SSR gereksinimi çıkarsa.
