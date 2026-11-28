# Survival animasyonları

| Kaynak | Lisans | İçe aktarılan dosyalar |
| --- | --- | --- |
| [Quaternius Universal Animation Library Standard](https://quaternius.itch.io/universal-animation-library), [Godot Asset Store yayını](https://store.godotengine.org/asset/quaternius/universal-animation-library/) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | Orijinal Unity FBX ve üreticinin lisans dosyası |
| [Quaternius Universal Animation Library 2 Standard](https://quaternius.itch.io/universal-animation-library-2) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | Kök hareketi taşımayan Unity FBX ve üreticinin lisans dosyası |
| [KinemIQ Mining](https://kinemiq.app/animations/action-mining/), [yönlü yürüyüş](https://kinemiq.app/free-walk-cycle-animations/), [balıkçılık](https://kinemiq.app/animations/action-cast-a-fishing-rod/) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | Quaternius UAL2 kaynaklı ücretsiz katalog klipleri. KinemIQ retarget ve 30 FPS örnekleme uyguladı. GLB dosyaları Blender ile FBX'e dönüştürüldü ve kaynak root konum kanalı çıkarıldı. |

[Human Crafting Animations FREE](https://assetstore.unity.com/packages/3d/animations/human-crafting-animations-free-157920) projeye aktarılmadı. Bu paketi eklemek için Unity hesabıyla Asset Store ve Package Manager üzerinden import gerekir.

## Bağlantılar

| Kullanım | AnimationClip |
| --- | --- |
| Bekleme, ileri yürüyüş ve koşu | `Rig\|Idle_Loop`, `Rig\|Walk_Loop`, `Rig\|Jog_Fwd_Loop` |
| Geri ve yanal yürüyüş | `Walk_Bwd_Loop`, `Walk_L_Loop`, `Walk_R_Loop` |
| Ağaca balta | `Armature\|TreeChopping_Loop`. Savurma ve toparlanma tek döngü içinde, darbe yaklaşık %66'da. |
| Kayaya kazma | `Pickaxe_Mining_Fixed`. Kaynak `Mining_Loop` klibinin omuz, önkol, bilek ve kavrama eğrileri kadın Avatar'a göre düzeltilmiş ayrı kopyası. Darbe yaklaşık %68'de. |
| Alçak ve yüksek konumdan toplama | `Armature\|Farm_Harvest` diz çökerek uzanma için, `Rig\|PickUp_Table` yüksek konum için. |

`Survival Player.controller` mevcut `MoveX`, `MoveZ` ve `Speed` parametre adlarını kullanır. İki boyutlu Blend Tree gerçek yerel hareket yönüne göre seçim yapar. Hız ve gitme yönüne dönme kararı mevcut PlayerMovement'ten gelir. Tool Actions, üst gövde maskesi ile bacak animasyonunu alttaki katmana bırakır. Pickup Actions tam gövde kullanır. Rigidbody hareketi sürdürür ve Apply Root Motion kapalıdır.

PlayerInteraction, E ile geçerli bir alet etkileşimi başlatır. PlayerAnimationController darbe anında bir kez geri çağırır. Hedef veya eldeki alet değişirse PlayerInteraction darbeyi iptal eder. Aynı animasyon bitmeden tekrar E basmak ek vuruş üretmez. F, mevcut toplama işlemi başarılı olunca toplama animasyonu ister.

Kazma tutuşu, animasyon boyunca kazma nesnesinin local rotation değerine uygulanan sabit bir el-uzayı ofsetidir. Kazma için dünya eksenlerinden kare başına dönüş türetilmez. Tool Actions katmanındaki Humanoid IK pass, yalnızca kazma kullanımında sol el desteğini etkinleştirir. Tam sol el teması, kolun erişimi ve mevcut modelin skin ağırlıklarıyla sınırlıdır.

## Daha sonra bağlanabilecek klipler

Taşıma için `Armature|Walk_Carry_Loop`, oturma için `Rig|Sitting_Enter`, `Rig|Sitting_Idle_Loop`, `Rig|Sitting_Exit`, tüketim için `Armature|Consume`, üretim için `Rig|Fixing_Kneeling` ve balıkçılık için `Fish_Cast`, `Fish_Cast_Idle_Loop`, `Fish_Reel` kullanıma hazır kliplerdir. Bağımsız kürek kazısı, çapa, kaldırma, taşıma bekleyişi ve yere bırakma klipleri eşleştirilmedi. Mevcut alet animasyonu köprüsü Shovel ve Hoe için uygun Animator durumları eklendiğinde kullanılabilir.

Zıplama, havada kalma, düşme ve iniş oyuncu grafiğinde yoktur. Kütüphanelerdeki orijinal klipler kaynak FBX dosyalarında bulunur.
