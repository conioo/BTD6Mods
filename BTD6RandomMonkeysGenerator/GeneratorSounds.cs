using BTD_Mod_Helper.Api;
using BTD_Mod_Helper.Extensions;
using Il2CppAssets.Scripts.Models.Audio;
using Il2CppAssets.Scripts.Models.Towers;
using Il2CppAssets.Scripts.Models.Towers.Behaviors;
using Il2CppAssets.Scripts.Models.Towers.Behaviors.Abilities.Behaviors;
using Il2CppAssets.Scripts.Unity;
using UnityEngine;

namespace BTD6RandomMonkeysGenerator
{
    internal static class GeneratorSounds
    {
        internal const string ClipPlace = "GeneratorPlace";
        internal const string ClipSelect1 = "GeneratorSelect1";
        internal const string ClipSelect2 = "GeneratorSelect2";
        internal const string ClipSelect3 = "GeneratorSelect3";
        internal const string ClipUpgrade = "GeneratorUpgrade";
        internal const string ClipSell = "GeneratorSell";
        internal const string ClipSpawnMonkey = "GeneratorSpawnMonkey";
        internal const string ClipSurge = "GeneratorSurge";

        private static float lastSpawnSoundTime = -10f;
        private const float SpawnSoundCooldownSeconds = 0.35f;

        internal static SoundModel CreateSound(string clipName)
        {
            return new SoundModel(
                $"SoundModel_MonkeysGenerator_{clipName}",
                ModContent.GetAudioClipReference<Main>(clipName));
        }

        internal static void ApplyTowerInteractionSounds(TowerModel towerModel)
        {
            if (towerModel == null)
            {
                return;
            }

            towerModel.RemoveBehaviors<CreateSoundOnTowerPlaceModel>();
            towerModel.RemoveBehaviors<CreateSoundOnSelectedModel>();
            towerModel.RemoveBehaviors<CreateSoundOnUpgradeModel>();
            towerModel.RemoveBehaviors<CreateSoundOnSellModel>();

            var placeSound = CreateSound(ClipPlace);
            towerModel.AddBehavior(CreateCreateSoundOnTowerPlaceModelExt.Create(new CreateCreateSoundOnTowerPlaceModelExt.Args
            {
                name = "CreateSoundOnTowerPlaceModel_MonkeysGenerator",
                sound1 = placeSound,
                sound2 = placeSound
            }));

            var select1 = CreateSound(ClipSelect1);
            var select2 = CreateSound(ClipSelect2);
            var select3 = CreateSound(ClipSelect3);
            towerModel.AddBehavior(CreateCreateSoundOnSelectedModelExt.Create(new CreateCreateSoundOnSelectedModelExt.Args
            {
                name = "CreateSoundOnSelectedModel_MonkeysGenerator",
                sound1 = select1,
                sound2 = select2,
                sound3 = select3,
                sound4 = select1,
                sound5 = select2,
                sound6 = select3,
                altSound1 = select2,
                altSound2 = select3
            }));

            var upgradeSound = CreateSound(ClipUpgrade);
            towerModel.AddBehavior(CreateCreateSoundOnUpgradeModelExt.Create(new CreateCreateSoundOnUpgradeModelExt.Args
            {
                name = "CreateSoundOnUpgradeModel_MonkeysGenerator",
                sound = upgradeSound,
                sound1 = upgradeSound,
                sound2 = upgradeSound,
                sound3 = upgradeSound,
                sound4 = upgradeSound,
                sound5 = upgradeSound,
                sound6 = upgradeSound,
                sound7 = upgradeSound,
                sound8 = upgradeSound
            }));

            var sellSound = CreateSound(ClipSell);
            towerModel.AddBehavior(CreateCreateSoundOnSellModelExt.Create(new CreateCreateSoundOnSellModelExt.Args
            {
                name = "CreateSoundOnSellModel_MonkeysGenerator",
                sound = sellSound
            }));
        }

        internal static CreateSoundOnAbilityModel CreateAbilitySoundBehavior(string abilityModelName)
        {
            return new CreateSoundOnAbilityModel(
                $"CreateSoundOnAbilityModel_{abilityModelName}",
                CreateSound(ClipSurge),
                null,
                null);
        }

        internal static void ResetCooldown()
        {
            lastSpawnSoundTime = -10f;
        }

        internal static void PlaySpawnSound()
        {
            float now = Time.realtimeSinceStartup;
            if (now - lastSpawnSoundTime < SpawnSoundCooldownSeconds)
            {
                return;
            }

            if (Game.instance?.audioFactory == null)
            {
                return;
            }

            var clip = ModContent.GetAudioClip<Main>(ClipSpawnMonkey);
            if (clip == null)
            {
                return;
            }

            lastSpawnSoundTime = now;
            clip.Play("FX", 0.42f);
        }
    }
}
