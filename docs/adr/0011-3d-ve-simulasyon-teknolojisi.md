# ADR-011: 3D ve simülasyon teknolojisi

- **Durum:** Kabul edildi
- **Tarih:** 2026-12-20
- **Karar verenler:** Takım lideri, Melisa, Zehra

## Bağlam

- Ölçü adımında "Nasıl ölçülür?" ile dönebilen bir mankende ölçünün alınacağı bölge ve talimat gösterilir (FR-6.4). Prototipte yalnızca göğüs çevresi vardır (g6-13); diğer ölçüler v1.0'dadır.
- v1.0'da animasyonlu dersler ve dikiş simülasyonları (E7, E8) ile kıyafetin 3D önizlemesi (FR-4.8) gelecektir. Seçilen teknoloji bunlarda da kullanılabilmelidir.
- Ön yüz React ve TypeScript ile yazılır (ADR-004). Sihirbazın geri kalanı 3D kütüphanelerini indirmemelidir.
- Gerçek bir kişiyi tasvir eden model kullanılmaz; manken modelinin lisansı açık olmalıdır.

## Seçenekler

### 1. React Three Fiber (three, @react-three/fiber, @react-three/drei)

Three.js, React bileşenleri olarak yazılır.

- **Artıları**
  - React ile aynı bileşen modeli; durum ve olaylar sihirbazdakiyle aynı biçimde yönetilir.
  - `React.lazy` ile ayrı bir parça olarak geç yüklenebilir.
  - drei hazır kamera kontrolü, glTF yükleme ve etiket bileşenleri verir.
  - Üç paket de MIT lisanslıdır.
- **Eksileri**
  - Three.js'in kendisi büyük bir pakettir; ayrı parça olarak yüklenmesi şarttır.

### 2. Babylon.js

Kendi sahne ve motor yapısı olan bir 3D motoru.

- **Artıları**
  - Güçlü araçlar ve fizik desteği.
- **Eksileri**
  - React ile birlikte kullanmak için ek bir katman gerekir; ekip iki farklı model öğrenir.
  - Paket boyutu React Three Fiber'dan büyüktür.

### 3. Unity WebGL

Sahne Unity'de hazırlanır ve sayfaya gömülür.

- **Artıları**
  - Oyun motoru araçları; simülasyonlar için zengin.
- **Eksileri**
  - Çok büyük indirme ve uzun açılış süresi; telefonlarda zayıf.
  - React uygulamasıyla iletişim zordur; ayrı bir araç zinciri ve C# projesi gerekir.

## Karar

**React Three Fiber** (three, @react-three/fiber, @react-three/drei).

- 3D kesit kendi klasöründe bağımsız bir bileşendir (g6-13) ve ölçü adımına g6-14'te bağlanır.
- Bileşen `React.lazy` ile geç yüklenir; sihirbazın geri kalanı 3D paketlerini indirmez.
- Manken modeli CC0 lisanslı bir glTF dosyasıdır (2 MB altı); kaynağı ve lisansı repoda belgelenir.

## Gerekçe

- React ile aynı bileşen modeli, ekibin tek bir dil ve yapı ile çalışmasını sağlar (ADR-004).
- Geç yüklenebilen ayrı bir parça, ana sayfa ve sihirbazın açılış süresini etkilemez.
- Aynı teknoloji v1.0'daki ders simülasyonlarında ve 3D kıyafet önizlemesinde yeniden kullanılabilir.

## Sonuçlar

- **Olumlu:** Tek teknoloji ile ölçü rehberi, dersler ve önizleme yapılabilir.
- **Olumsuz:** 3D parçası büyüktür: 1.020,39 kB (gzip 272,24 kB). Yalnızca rehber açılınca iner; ana parça 3D paketlerini içermez ve g6-13 ile g6-14 sonunda 953,19 kB'tan 962,52 kB'a (gzip 274,72 → 277,54 kB) çıkmıştır.
- **Takip edilecekler:**
  - Model lisansı kuralı: yalnızca CC0; gerçek kişiyi tasvir eden model yok.
  - Ölçüm (26 Aralık 2026, g6-13 ve g6-14): rehberin açılışı yerel üretim derlemesinde yaklaşık 0,9 sn; yazılımsal WebGL ile ve ağ gecikmesi olmadan ölçüldü. Gerçek telefonda ölçülmedi.
  - Uygun CC0 terzi mankeni bulunamadığı için model (444 KB) basit geometrilerden özgün üretildi ve CC0 olarak yayımlandı: `frontend/public/models/LICENSE.md`.
  - 26 Aralık 2026: Takım liderinin kararıyla 3D rehber, v1.0 beklenmeden şablonların kullandığı 9 ölçüye genişletildi (FR-6.5). Model 914 KB, 3D parçası 1.021,15 kB (gzip 272,49 kB), ana parça 964,88 kB (gzip 278,37 kB) oldu.
  - US-201'deki en az 10 ölçü ile kadın ve erkek manken v1.0'dadır.
