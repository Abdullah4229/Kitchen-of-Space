# Kitchen of Space - Proje Yol Haritasi ve Yapilacaklar Listesi (v3.0)

## Tamamlanan Asamalar Ozeti (Asama 1 - Asama 14.5 & v3.0)
- [x] **Asama 1 - 7:** Sifir yercekimi fizigi (`ZeroGravityFloating2D`), coklu dokunmatik surukle-birak (`InteractionManager2D`), `ObjectPoolManager2D`, `SafeAreaHelper2D`, `SoundManager2D`, `VFXManager2D`.
- [x] **Asama 8 - 11:** 3 Uzayli musteri turu (`Zorgon`, `Lumina`, `Pyrox`), yemek yeme ve sinirlenme animasyonlari, dikey (Portrait `1080x1920`) ekran mimarisi, 3 yemekli mutfak duzeni (`SpaceBurger`, `SpaceMenemen`, `CosmicStew`) ve 3 sutunlu spiralli Tarif Defteri (`RecipeChecklistUI2D`).
- [x] **Asama 12 - 14.5:** Servis salonu, mutfakta canli musteri sabir bari, Robot Garson bozulma/tamir mekanigi, AdMob & Firebase entegrasyonu, `2x Kazanc` reklam teklifi (ekranin sol ortasindan hafif yukarida `y = 0.58f`), `MainMenuScene` ve `HowToPlayScene`, 3 dil destegi (`EN`, `TR`, `PT-BR`), Instagram & YouTube butonlari.
- [x] **v3.0 Eklemeleri:**
  - `SampleScene` her acildiginda (`MainMenuScene` veya `HowToPlayScene` uzerinden) sirali dikey giris sinematigi (`hero_flyby.mp4` -> `restoran_animasyon.mp4`) ve yuksek kaliteli orijinal cozunurluklu (`VideoBitrateMode.High`, `VideoSpatialQuality.HighSpatialQuality`, `VideoResizeMode.OriginalSize`) H.264 video ayarlari (`IntroCinematicPlayer2D`, `IntroVideoOptimizerEditor2D`).
  - Sade ve odullendirici 4 ana gorev serisi x 3 asama = 12 buyuk hedef (`QuestManager2D`) ve dikey uyumlu `Modal_Quests`.
  - Google Play Games Services (`GooglePlayGamesManager2D`) Bulut Kayit (`CloudSaveSnapshot`), Basarim ve Skor Tablosu altyapisi + Gorevler ve Ayarlar pencerelerinde Play Store `Bizi Puanlayin` (`Rate Us`) butonu.
  - Kapi ikonlu (`Icon_RoomDoor`), `0.36s` seri gecisli, zoom-punch ve neon speed-lines efektli oda gecisi (`RoomNavigationManager2D`).
  - Surum numaralarinin proje (`bundleVersion: 6.0`, `AndroidBundleVersionCode: 6`), ana menu ve ayarlar penceresinde `6.0` olarak guncellenmesi.

---

## YAPILACAKLAR LISTESI (Onayli Sira ve Aktif Gelistirme Plani)

### 1. Acil Hata Duzeltmeleri, Garson Suresi ve Internet Kontrolu (Tamamlandi)
- [x] **1.1. 3. Masadaki Siparis Balonu (Menemen Ikonu) Hatasi:**
  - 3. masada (`Customer_Alien_03`) uzaylinin istedigi yemek (`desiredDish`) rastgele seciliyor ve dogru yemegi istiyor, fakat kafasinin ustundeki siparis balonunda (`OrderBubble/DishIcon`) hep Menemen gozukuyordu.
  - 3. masanin `burgerSprite` / `stewSprite` referanslari ve balon ikon guncellemesi duzeltildi (`SampleScene` icindeki `Customer_Alien_03` ve `04` referanslari baglandi, ayrica `Customer2D.GetSpriteForDish` icine otomatik yedek cozumleyici eklendi).
- [x] **1.2. Garson & Musteri Siparis Bekleme Suresi Revizyonu (+8 sn Menemen ve Guvec Ek Suresi):**
  - Garsonun musteri oturduktan sonra 10 sn bekleme gecikmesi kaldirildi (`WaiterController2D`); musteri oturur oturmaz garson hemen gidip siparisi aliyor.
  - Garson siparisi aldiginda yemek hazirlama suresine (`WaitingForFood`) **+12 saniye** ekstra yesil bar suresi eklendi (`Customer2D`).
  - Ayrica cok malzemeli tencere yemekleri olan **Menemen (`SpaceMenemen`) ve Guvec (`CosmicStew`)** siparislerinde uzaylinin yemek bekleme suresine (`WaitingForFood` Yesil Bar) **+8 saniye ekstra sure** eklendi.
  - Garson yokken uzaylinin siparis alinmasini bekleme suresi (`WaitingToOrder`) +7 sn daha uzatilarak **27 saniye** (`12 sn Yesil + 8 sn Sari + 7 sn Kirmizi`) yapildi (27 sn icinde siparis alinmazsa kizip masadan kalkiyor).
- [x] **1.3. Gonullu Internet & Google Play Games Baglantisi (Oyuncuyu Zorlamadan Tesvik):**
  - Oyuncunun karsisina oyunu kilitleyen sert "Internet Gerekli" ekrani cikarilmaz (`InternetConnectionGuard2D.cs` oyunu durdurmaz).
  - Bunun yerine internet acildiginda arka planda otomatik Google Play Games bulut kaydi, basarim ve Skor Tablosu (Leaderboard) senkronizasyonu yapilarak oyuncu gonullu olarak cevrimici kalmaya tesvik edilir.

### 2. Dopamin Odakli Yeni Oyun Ekonomisi, 3 Masa Duzeni & Gezegen Gecis Sistemi (Tamamlandi)
- [x] **2.1. Once Yemek Acma & Dopamin Akisi (Yeni Fiyatlandirma):**
  - Yemek acmak masa acmaktan daha zevkli oldugu icin oyuncu once yeni yemek acarak erken dopamin alir, ardindan masa + guvec + yeni gezegen hedefiyle ilerler:
    1. **Baslangic:** 1. Masa acik, **Uzay Hamburgeri (`SpaceBurger`)** acik.
    2. **Uzay Menemeni (`SpaceMenemen`):** **`200 Altin`** (`GameManager2D.cs`, `CookingPotStation2D.cs`).
    3. **Masalar ve Garson:** 2. Masa (`200 Altin`), Robot Garson (`300 Altin`) ve **Son Masa (3. Masa): `400 Altin`** (`Customer2D.cs`).
    4. **Galaktik Guvec (`CosmicStew`):** **`600 Altin`**.
    5. **Siradaki Gezegeni (2. Restorani) Acma:** **`700 Altin`** (`PlanetPortalStation2D.cs`).
- [x] **2.2. 4. Masanin Kaldirilmasi ve Yerine Gezegenler Arasi Gecis Butonu & Gecis Videolari:**
  - Salonda **4. Masa kaldirildi** (`Customer_Alien_04` ve `Customer_Table_04` devre disi birakildi, toplam 3 musteri masasi var; mutfaktaki masa durum bari `GameHUD2D` uzerinde 3 genis sutuna `M1, M2, M3` uyarlandi).
  - 4. masanin bulundugu yerde **Gezegenler Arasi Gecis Portali (`PlanetPortalStation2D.cs`)** yer aliyor.
  - Gezegenler arasi gecis yapilirken `IntroCinematicPlayer2D` uzerinden dikey tam ekran sinematik gecis videosu oynatilarak 1. ve 2. gezegen arasinda gecis yapiliyor.
- [x] **2.3. Gezegen Acma Sartlari, Manuel Rutbe Atlama Onayi (XP / Rutbe) & Sadelesmis 12 Muhim Gorev:**
  - Siradaki gezegeni (`700 Altin`) acabilmek icin: **Tum masalar (3 masa) acilmis, Robot Garson alinmis ve tum yemekler (Burger, Menemen, Guvec) acilmis olmali.** Portalin uzerinde ve Gorevler penceresinde (`2. Gezegen: X/3 Sart`) ilerleme canli gorunur.
  - **Sef Tecrubesi (XP) ve Manuel Onayli Rutbe Sistemi (`ChefExperienceManager2D.cs`):**
    - Oyuncu dograma (`+2 XP`), pisirme (`+8 XP`), servis (`+14 XP`), hiz bahsisi (`+8 XP`) ve gorev odulu toplama (`+45 XP`) ile XP kazanir.
    - **Manuel Rutbe Atlama Onayi (Tek Seferde 1 Rutbe):** Yeterli XP toplandiginda oyun kendi kendine otomatik rutbe atlamaz (`IsRankUpReadyToApprove = true`) ve XP bir sonraki rutbe sinirinda (`GetNextRankTargetXp()`) sabitlenerek oyuncunun onayi beklenir; boylece ust uste 2-3 rutbe birden atlanmasi engellenir. Ustteki **Gorevler** butonu altin renginde parlar; oyuncu Gorevler penceresini acip ustteki **"RUTBE X ONAYLA (+%Y HIZ!)"** (`Btn_ApproveRankUp`) butonuna basarak rutbe atlamayi bizzat onaylar ve kutlama efektini baslatir.
    - **Tecrubenin Oynanisa Dogrudan Faydasi:** Onaylanan Sef rutbesi (`SpaceKitchen_ChefApprovedRank`, Rutbe 1..7) arttikca `CookingPotStation2D` ve `BurgerAssemblyStation2D` ocaklarindaki **yemek pisme sureleri `+%5` ile `+%30` arasinda kademeli olarak azalir**.
  - **Tum 12 Gorevin Ayni Anda Ekranda Gorunmesi & Yalnizca XP Odullu Olmasi (`QuestManager2D.cs`, `GameHUD2D.cs`):**
    - Gorevler penceresi (`Modal_Quests`) acildiginda arka planda oyun %100 durur (`Time.timeScale = 0f` ve `GameManager2D.SetPaused(true)` her karede korunur); boylece oyuncu odullerini toplarken musteriler kacmaz.
    - Gorevler **Altin vermez (0 Altin)**; restoran ekonomisini hizlandirmamak icin gorev odulleri **yalnizca Sef XP'si** verir:
      1. **Galaktik Servis:** `15 / 45 / 100` Musteri Siparisi Servis Et (`+40 / +75 / +130 XP`).
      2. **Usta Ocak:** `15 / 45 / 100` Sicak Yemek Pisir (`+40 / +75 / +130 XP`).
      3. **Yildirim Sef:** `10 / 30 / 70` Kez Yesil Bar Hiz Bahsisi Al (`+45 / +85 / +140 XP`).
      4. **Galaktik Imparatorluk:** `3 Masayi Ac ve Garsonu Ise Al (3/3)` (`+60 XP`), `Menemen ve Guvec Ocaklarini Ac (2/2)` (`+100 XP`), `2. Gezegeni (Tatli Gezegeni) Ac (1/1)` (`+160 XP`).
    - Ustteki **Gorevler** butonu yalnizca gercekten toplanabilir bir gorev odulu (`AL +XX`) veya onay bekleyen Rutbe Atlama oldugunda parlar.
  - **Gercek Google Play Games Liderlik Tablosu (`GooglePlayGamesManager2D.ShowRealLeaderboardUI`):**
    - Sahte/yapay rakip oyuncular kaldirildi. Gorevler penceresinin en altindaki **`LIDERLIK TABLOSU`** (`Btn_OpenLeaderboard`) butonu dogrudan gercek Google Play Games yerel Liderlik Tablosunu (`LeaderboardChefXpId = "CgkI37OBh98bEAIQAQ"` - *Galaktik Sef Siralamasi*) acar ve gercek oyuncularin XP puanlarini siralar.
  - **Bizi Puanlayin (`Rate Us`) Butonu (`GameHUD2D.cs`, `SettingsModalUI2D.cs`):**
    - Hem Gorevler penceresinin hem de Ayarlar penceresinin altindaki `GOOGLE PLAY BAGLA` butonunun yanindaki ikinci buton **`BIZI PUANLAYIN` (`RATE US ON PLAY STORE` / `AVALIE-NOS NA LOJA`)** olarak guncellendi ve tiklandiginda dogrudan `https://play.google.com/store/apps/details?id=com.ucgen6.kitchenofspace` magaza sayfasini acar.

### 3. Haftada 2 Defa (Carsamba ve Pazar) Otomatik Yerel Bildirim & Yeni Sozsuz Muzik (Tamamlandi)
- [x] **3.1. Haftada 2 Gun (Carsamba & Pazar) Otomatik Bildirim Daveti (Tamamlandi):**
  - Oyuncuyu sikmayacak sekilde haftada sadece 2 kez (**Carsamba saat 19:30 ve Pazar saat 19:30** yerel saat ile) `WeeklyNotificationScheduler2D.cs` ve yerel Android `SpaceKitchenNotificationReceiver.java` (`AlarmManager.setAndAllowWhileIdle`) uzerinden 3 dilde (`EN`, `TR`, `PT-BR`) otomatik bildirim planlandi.
- [x] **3.2. Ortama Uygun Sozsuz Muzik Entegrasyonu (Tamamlandi):**
  - `Lunch_Break_on_Mars.mp3` ve `Morning_in_the_Mess_Hall.mp3` dosyalari `Assets/Audio/Music/` klasorune duzenli sekilde yerlestirildi, mobil RAM dostu `Streaming` (2D, Vorbis %70, `loadInBackground: 1`) olarak ayarlandi ve `SoundManager2D` uzerinde sirali calma listesi (`musicPlaylist`) olarak hem `MainMenuScene` hem `SampleScene` icine baglandi.

### 4. 2. Gezegen: Galaktik Tatli Restorani (`SweetPlanetScene`) & Gezegen Gecis Videolari (Tamamlandi)
- [x] **4.1. `SampleScene` Kopyalanarak 2. Oyun Sahnesinin (`SweetPlanetScene.unity`) Kurulmasi:**
  - `SampleScene.unity` birebir kopyalanarak `Assets/Scenes/SweetPlanetScene.unity` olusturuldu ve `EditorBuildSettings` listesine eklendi; istasyon olcekleri (`localScale`), sifir yercekimi fizigi, kamera gecisi ve tanidik HUD duzeni korundu.
  - **5 Tatli Malzemesi (`SweetPlanetSprites2D.cs`, `Assets/Sprites/SweetPlanet/`, `Assets/Prefabs/SweetPlanet/`):** Cilek (`RawStrawberry -> SlicedStrawberry`), Muz (`RawBanana -> SlicedBanana`), Kakao (`RawCocoa -> CrushedCocoa`), Tatli Hamuru (`WaffleBatter`) ve Yildiz Kremasi (`StarCream`).
  - **3 Uzay Tatlisi Menusu:**
    1. **Kozmik Waffle (`CosmicWaffle`):** Baslangicta acik (`Hamur + Dilim Cilek + Yildiz Kremasi`, `25 Altin` kazanc).
    2. **Galaktik Cikolatali Sufle (`GalacticSouffle`):** `250 Altin` kilit acma (`Hamur + Kirilmis Kakao + Dilim Muz + Yildiz Kremasi`, `42 Altin` kazanc).
    3. **Yildiz Dondurma Kupasi (`StarSundae`):** `650 Altin` kilit acma (`Dilim Cilek + Dilim Muz + Kirilmis Kakao + Yildiz Kremasi`, `60 Altin` kazanc).
  - Ortak Altin kasasi ve Sef Rutbesi korunurken, 2. Gezegene ozel masa (`0 / 250 / 450 Altin`), garson (`350 Altin`), tatli kilitleri, pastel pembe-mor nebula atmosferi (`SweetPlanetAtmosphere2D.cs`) ve 3 sutunlu Tatli Tarif Defteri (`WAFFLE | SUFLE | DONDURMA`) devreye alindi.
- [x] **4.2. Gezegenler Arasi Ozel Gecis Videolari (`PlanetPortalStation2D.cs`):**
  - 1. Gezegen -> 2. Gezegen (`planet_1_to_2.mp4`) ve 2. Gezegen -> 1. Gezegen (`planet_2_to_1.mp4`) gecislerinde `Assets/Sprites/Giris/` veya `Assets/Resources/Transitions/` altindaki dikey H.264 videolar tam ekran oynatilip hedef sahne (`SweetPlanetScene` / `SampleScene`) otomatik yukleniyor (`IntroVideoOptimizerEditor2D.cs` bu dosyalari otomatik yuksek kaliteye optimize eder).

### 5. Cift Modlu Online Sistem (2 Kisilik Co-op & 1v1 Ascilik Duellosu) ve Son UI Tasarimi (Tamamlandi)
- [x] **5.1. Cift Modlu Online Ag Altyapisi (`OnlineSessionManager2D.cs`), Online Lobi (`OnlineHubModalUI2D.cs`) ve Oyun Ici HUD (`OnlineMatchHUD2D.cs`):**
  - Ana Menuye (`MainMenuScene`) `ONLINE OYNA` (`Button_OnlinePlay`) butonu ve 6 haneli oda kodlu / hizli eslesmeli **Galaktik Online Merkezi (`Modal_OnlineHub`)** eklendi.
  - **Mod 1 (2 Kisilik Co-op Mutfak):** Iki oyuncunun ayni restoranda birlikte dograma, pisirme ve servis yapmasi; kazanilan Altin, Sef XP, hazir tabaklar ve takim arkadasinin oda konumu (`Mutfakta` / `Salonda`) canli senkronize edilir.
  - **Mod 2 (1v1 Canli Ascilik Duellosu):** Ayni deterministik musteri siparis dizisine karsi 90 saniyelik canli skor yarisi (`SEN vs RAKIP`), ust barda geri sayim + canli skor tabelasi ve sure sonunda kazanan sefe `+60 Altin & +50 Sef XP` zafer odulu (`Modal_DuelResult`).
  - Hem Unity Gaming Services (`Relay + Lobby + Auth`) bulut odalarini hem yerel/hotspot UDP aninda eslesmeyi hem de tek cihazda aninda baslatilabilen Yardimci/Rakip Sef modunu destekler.

### 6. Interaktif Ilk Gun Ogreticisi (Onboarding & Mini Tutorial)
- [ ] **6.1. Adim Adim Ilk Siparis Rehberi:**
  - Oyuna ilk kez giren oyuncuya ok/parmak isaretleriyle temel dongunun uygulamali gosterilmesi.

### 7. Sera Odasi Ici Tarim & Fazla Hasadi Markete Satma
- [ ] **7.1. Sera Icine Giris, Tarim ve Fazla Mahsul Satisi:**
  - Serada tohum ekme/hasat etme ve fazla urunleri markete satarak ekstra altin kazanma.

### 8. Tek Kisilik Zamana Karsi Hizli Challenge Modu (Cooking Rush & Service Rush)
- [ ] **8.1. Cooking Rush & Service Rush:**
  - Belirli surede maksimum yemek pisirme veya servis yapma yarisi ve Bronz/Gumus/Altin kupa odulleri.
