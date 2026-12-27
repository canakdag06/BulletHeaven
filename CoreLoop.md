# BulletHeaven — Core Loop

Bu dosya, oyunun hedef döngüsü ve kilit tasarım kararlarıdır. Sonraki oturumlarda uygulama buna göre yapılır.

Durum: tasarım kilitlendi. Uygulama henüz başlamadı.

## Mevcut durum

Oyun oynanabilir bir temel üzerinde:

- 6 aktif silah, 7 pasif
- `WeaponBase`, hedefleme, ScriptableObject düşman tanımları
- Level geçişi, EXP, level-up kartları, HUD
- 3 harita, harita başına düşman tipleri
- Ölünce / süre dolunca kill özeti

Şu an kazanma koşulu süre dolmasıdır (`PlayingState` → `GameWonState`). Yeni döngü bunu heykel hedefiyle değiştirir.

Aktif silahlar: Mana Wisps, FireLash, Void Orbs, Shock Flask, Elder Tome, Thunderbolt.  
Pasifler: Wrath, Cooldown, Move Speed, HP Regen, Pickup Radius, Spread, Max Health.  
Her aktif silah 8 run içi seviyeye sahiptir.

## Oyunun amacı

Kısa vade: haritadaki heykelleri aktive et, son boss'u öldür, bölümü bitir.  
Orta vade: yeni harita, zorluk ve silah aç.  
Uzun vade: Soul biriktir, silahları ve pasifleri kalıcı güçlendir.

İçerik sayısı Vampire Survivors kadar büyük olmak zorunda değil. Derinlik, mevcut silahlar, heykel ritmi ve meta ilerlemeden gelir.

## Run döngüsü

1. Oyuncu Mana Wisps ile başlar.
2. Haritadaki heykelleri arar.
3. Heykel dairesine girince aktivasyon başlar.
4. Ara heykel dolunca büyük düşman dalgası gelir.
5. Son heykel dolunca boss gelir.
6. Boss ölünce bölüm tamamlanır ve sandık düşer.
7. İlk geçişte sandık yeni silah açar. Tekrar geçişte Soul verir.

Süre kazanma koşulu değildir. Geçen süre, mevcut `WaveStage` sistemiyle spawn temposunu sıkılaştırır.

## Haritalar ve zorluk

3 harita × 3 zorluk = 9 bölüm.

Zorluk yalnızca can çarpanı değildir. Heykel sayısı, aktivasyon süresi ve spawn yoğunluğu da değişir.

| Zorluk | Heykel sayısı | Aktivasyon süresi |
|---|---|---|
| Kolay | 3 | ~8 sn |
| Orta | 4 | ~12 sn |
| Zor | 5 | ~15 sn |

İlerleme sırası:

- Harita 1 Kolay geçilmeden Harita 1 Orta açılmaz.
- Bir haritanın ilgili zorluğu bitmeden sonraki haritaya geçilmez.
- `UnlockedLevelIndex` tek sayı yerine açık bölüm listesine çevrilir.

## Silah kilitleri

Başlangıçta açık olanlar:

- Aktif: Mana Wisps, FireLash
- Pasif: hepsi

FireLash, ilk level-up kartlarında seçilebilir. Oyuncu run'a yalnızca Mana Wisps ile başlar.

Açılacak 4 aktif silah vardır; 9 bölümün her biri ayrı silah vermez.

| Bölüm | İlk geçiş ödülü |
|---|---|
| Harita 1 Kolay | Void Orbs |
| Harita 1 Orta | Shock Flask |
| Harita 2 Kolay | Elder Tome |
| Harita 2 Orta | Thunderbolt |
| Diğer 5 bölüm | Soul bonusu |

Kilitli silah level-up kartlarına düşmez. `UpgradeOfferGenerator` yalnızca açık silahları sunar.

## Heykel kuralları

- Heykeller haritaya serpiştirilir; spawn noktasından ve birbirinden uzak durur.
- 3D kamerada uzaktan görünsün diye ışık sütunu veya benzeri bir işaret gerekir. Keşfedilen heykel HUD'da işaretlenebilir.
- Oyuncu heykelin çevresindeki daireye girince aktivasyon başlar.
- Dairede kalındıkça tepedeki bar dolar.
- Daireden çıkınca bar, dolma hızının yarısı kadar geri iner.
- Aktivasyon sırasında normal düşman spawn'ı devam eder. Daire güvenli bölge değildir.

## Dalga ve boss

- Ara heykel tamamlanınca büyük düşman dalgası tetiklenir.
- Son heykel tamamlanınca boss tetiklenir.
- Her heykelde boss çıkmaz. Boss sıradanlaşmasın diye yalnızca sonda gelir.
- Boss için yeni model şart değildir. Mevcut bir düşman büyütülür, canı ve hasarı katlanır.
- Boss ölünce bölüm tamamlanmış sayılır. Sandık ödül anıdır; sandığı açmadan ölmek bölümü iptal etmez.

## Soul

Kalıcı para birimi: **Soul**.

Kill başına Soul, `EnemyDefinitionSO.tier` üzerinden hesaplanır:

| Tier | Soul |
|---|---|
| 1 | 1 |
| 2 | 3 |
| 3 | 5 |

- Soul run içinde yerden toplanmaz; kill sayacından hesaplanır.
- Ölümde de zaferde de kazanılan Soul tam yazılır.
- Run sonunda oyuncu kazandığı Soul'u görür ve isterse kalıcı upgrade ekranına gider.

## Kalıcı upgrade

Kalıcı upgrade, run içi seviyeyi atlamaz. Silah ve pasif run içinde yine seviye 1'den başlar.

İki katman ayrı kalır:

- Run içi seviye: o run'daki kart seçimleri
- Kalıcı rank: Soul ile alınan küçük bonus

### Aktif silahlar

Silah başına örnek 5 kalıcı rank:

- Rank 1: +%5 hasar
- Rank 2: −%4 cooldown
- Rank 3: +%5 hasar
- Rank 4: silaha göre +%8 alan veya hız
- Rank 5: küçük özel bonus (ör. FireLash +1 amount)

### Pasifler

- Kalıcı rank, o stat'ın tabanına küçük ek verir.
- Örnek: Wrath kalıcı rank 3 → +%6 taban hasar.
- Run içinde Wrath yine 1'den alınır ve %10 → %50 gider.

Kalıcı upgrade'in silahı run içinde 3. seviyeden başlatması kullanılmaz. 8 seviyeli silahlarda bu, run içi büyümeyi kısaltır.

## Yol haritası

Fazlar ayrı oturumlarda yapılabilir. Her faz bitince bu dosyadaki durum güncellenir.

### Faz 1 — Hedefi değiştir

- [x] Timer ile kazanmayı kaldır.
- [x] Haritaya 3 heykel koy.
- [x] Dairede kalınca bar dolsun, çıkınca yavaş insin.
- [x] Üç heykel dolunca bölüm bitsin.

### Faz 2 — Baskı ritmi

- Ara heykel bitince dalga.
- Son heykel bitince boss.
- Boss ölünce sandık.
- Sandık bu fazda yalnızca bölüm bitti desin.

### Faz 3 — Silah kilitleri

- Başlangıç havuzu: Mana Wisps, FireLash, tüm pasifler.
- İlk geçişte sandık yeni silahı açsın.
- Kilitli silah kartlara düşmesin.

### Faz 4 — Soul ve meta

- Kill'den Soul hesapla.
- Run sonu ekranı.
- Kalıcı upgrade menüsü.
- `GameSaveData`: Soul, açık silahlar, kalıcı rank'ler.

### Faz 5 — Zorluk ve bölüm seçimi

- 3×3 bölüm.
- Kolay / Orta / Zor için heykel sayısı, aktivasyon süresi, spawn.
- Ana menü ve bölüm seçimi.

### Faz 6 — Cila

- Heykel ışığı, bar, sandık açılışı, boss sunumu, Soul görseli, denge.

## Uygulama notları

- Boss ölümü bölümü tamamlar; sandık açılışı kilit için zorunlu değildir.
- İlk geçiş silah açar, tekrar geçiş Soul verir.
- Soul ölümde kesilmez.
- Kalıcı güç run içi kart seçiminin yerini almaz.
