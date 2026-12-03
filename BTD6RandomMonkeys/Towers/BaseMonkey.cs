using BTD_Mod_Helper.Api.Towers;
using BTD_Mod_Helper.Extensions;
using Il2CppAssets.Scripts.Models.Map;
using Il2CppAssets.Scripts.Models.Towers;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RandomMonkeys.Display;
using RandomMonkeys.MonkeysRandomGenerator;
using RandomMonkeys.Set;
using System;

namespace RandomMonkeys.Towers
{
    abstract class BaseMonkey : ModTower<RandomMonkeysSet>
    {
        public override string BaseTower => TowerType.SacrificialTotem;
        public override int TopPathUpgrades => 0;
        public override int MiddlePathUpgrades => 0;
        public override int BottomPathUpgrades => 0;
        public override bool DontAddToShop => true;
        public override string Icon => IconName + "-Icon";
        public override string Portrait => IconName + "-Icon";

        public abstract override string Description { get; }
        public abstract override string DisplayName { get; }

        public override int Cost => (int)MathF.Round(GeneratorMonkeys.GetRandomMonkeyCost(Index) * (float)BloonsMod.Main.PriceMultiplier);

        protected abstract string IconName { get; }
        internal abstract int Index { get; }

        public override void ModifyBaseTowerModel(TowerModel towerModel)
        {
            var newAreaType = new Il2CppStructArray<AreaType>(2);
            newAreaType[0] = AreaType.land;
            newAreaType[1] = AreaType.water;

            towerModel.areaTypes = newAreaType;
            towerModel.SetDisplay<RandomDisplay>();
        }
    }
}
