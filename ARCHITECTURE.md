# ⚔️ KÜLLERİN YOLU — 2D Oyun Temeli Mimarisi

> **Ana Mesaj:** *"İnsanı iyi veya kötü yapan tarafı değil, yaptığı seçimlerdir."*

Bu proje, **Unity 6 (`6000.7.0f1`)**, **URP 2D** ve **New Input System** (`UnityEngine.InputSystem`) üzerine kurulmuş, modüler ve doğrudan oynanabilir bir 2D karanlık-fantazi aksiyon/hikâye oyun temelidir.

---

## 🚀 Unity Editor'da 2 Tıkla Oynama

1. Unity Editor üst menüsünden **`Küllerin Yolu -> 2. Oynanabilir Sahneyi Kur ve Aç (KullerinYolu_Main)`** seçeneğine tıklayın.
   - Bu işlem tüm 7 bölüm ve seçim `ScriptableObject` varlıklarını `Assets/ScriptableObjects/` altında oluşturur ve `Assets/Scenes/KullerinYolu_Main.unity` sahnesini kurar.
   - Mevcut `SampleScene.unity` dosyasına dokunulmaz.
2. Unity'de **Play (`▶`)** tuşuna basın.
   - *(Alternatif olarak herhangi bir boş sahneye `KullerinYoluBootstrap` bileşeni eklemeniz bile tüm oyunu çalışma zamanında kurar ve başlatır.)*

---

## 🎮 Kontroller (New Input System)

| Tuş / Fare | Eylem |
|---|---|
| `A` / `D` veya `Sol` / `Sağ Ok` | Hareket |
| `Space` / `W` / `Yukarı Ok` | Zıplama |
| `Sol Tık` veya `J` | Kılıç Saldırısı |
| `Sağ Tık` veya `K` (Basılı) | Savunma / Kalkan |
| `Left Shift` veya `L` | Atılma (Kısa dokunulmazlık) |
| `Space` / `Enter` / `E` | Anlatıyı İlerlet |
| `1` / `2` / `3` veya Tıklama | Ahlaki Seçim Yap |

---

## 🧩 Ana Mekanikler ve Sistemler

1. **Tek Can (Permadeath) — `GameManager`:**
   - Şövalye öldüğünde oyun `PermadeathGameOver` durumuna geçer; tüm ilerleme ve insanlık sıfırlanarak baştan başlanır.
2. **Yara & İnsanlık Sistemi — `HumanitySystem` & `KnightHumanityVisuals`:**
   - Alınan her düşman darbesi hem Can hem de **İnsanlık (`0–100`)** azaltır.
   - 4 Aşama: **Saf Şövalye** (`75–100`), **Yaralı Ruh** (`50–74`), **Kül Kalpli** (`25–49`), **İnsanlıktan Kopmuş** (`0–24`).
   - İnsanlık düştükçe zırh rengi kararır, miğfer gözlüğü kızıllaşır, etraftaki kül/kor parçacıkları yoğunlaşır; saldırı gücü ve hız artarken savunma etkinliği düşer ve tarafsız askerlerin güveni azalır.
3. **Asker Davranışları — `SoldierAI2D`:**
   - Aynı üniformayı giyen askerler `Neutral`, `Ally`, `Fleeing`, `Betrayed`, `Sacrificing` ve `Dead` durumlarına geçebilir.
   - `Sacrificing` durumundaki askerler düşmanların hedef önceliğini (`IsDrawingAggro`) üzerine çekerek şövalyeye zaman kazandırır.
4. **Ahlaki Seçimler — `ChoiceManager`:**
   - Bölümlerdeki kritik anlarda oyuncuya merhamet veya acımasızlık seçenekleri sunar, seçimleri `RunChoiceLog` içine kaydeder ve final ekranında özetler.
5. **7 Bölümlü Senaryo Akışı — `ChapterManager` & `ChapterCatalog`:**
   - **Prolog – Köy Baskını** (Kral'ın kahkahasıyla kapanır)
   - **Bölüm 1 – Sessiz Sabah**
   - **Bölüm 2 – Kayıp Askerler**
   - **Bölüm 3 – İhanet**
   - **Bölüm 4 – Fedakârlık**
   - **Bölüm 5 – Son Kale** (Başkomutan Boss)
   - **Bölüm 6 – Son Savaş** (Kötü Kral Boss + zafer sonrası ölümcül yara ve askerlerin yanında veda)

---

## 📁 Klasör Yapısı

- `Assets/Scripts/Core/`: `GameEnums.cs`, `HumanitySystem.cs`, `GameManager.cs`, `CameraFollow2D.cs`, `GroundSurface.cs`, `ProceduralSpriteFactory.cs`
- `Assets/Scripts/Combat/`: `CombatInterfaces.cs`, `HealthComponent.cs`, `EnemyController2D.cs`
- `Assets/Scripts/Player/`: `KnightController2D.cs`, `KnightHumanityVisuals.cs`
- `Assets/Scripts/Soldiers/`: `SoldierData.cs`, `SoldierAI2D.cs`
- `Assets/Scripts/Choices/`: `ChoiceData.cs`, `ChoiceManager.cs`
- `Assets/Scripts/Chapters/`: `ChapterData.cs`, `ChapterCatalog.cs`, `StoryTriggerZone2D.cs`, `ChapterManager.cs`
- `Assets/Scripts/UI/`: `FloatingText2D.cs`, `GameUIManager.cs`
- `Assets/Scripts/Bootstrap/`: `KullerinYoluBootstrap.cs`
- `Assets/Scripts/Editor/`: `KullerinYoluSetupTool.cs`

---

## 🎨 Sonraki Adımlar (Sanat & Ses Entegrasyonu)

- `ProceduralSpriteFactory` yerine kendi pixel-art veya 2D iskelet (`Animator` + Sprite Sheet) prefab'larınızı `KnightController2D`, `SoldierAI2D` ve `EnemyController2D` altındaki `Visual` nesnelerine bağlayabilirsiniz.
- `ChapterManager.BuildChapterStage` içindeki temel zemin yerine her bölüm için özel **Tilemap** veya **2D Parallax** prefab'ları yükleyebilirsiniz.
- `HealthComponent.OnDamaged`, saldırı ve boss sahnelerine `AudioSource` klipleri ekleyebilirsiniz.
