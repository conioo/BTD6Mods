using BTD_Mod_Helper.Api.ModOptions;

namespace RandomMonkeys.Towers
{
    class Tier_1 : BaseMonkey
    {
        public override string Description => "Random Tower Tier 1";
        public override bool DontAddToShop => false;
        public override string DisplayName => "Tier 1";
        protected override string IconName => "Tier1";
        internal override int Index => 1;
        protected override int Order => 1;
        public override ModSettingHotkey Hotkey => BloonsMod.Main.RandomTier1;
    }
}
