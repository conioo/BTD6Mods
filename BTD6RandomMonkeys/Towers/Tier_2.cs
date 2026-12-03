using BTD_Mod_Helper.Api.ModOptions;

namespace RandomMonkeys.Towers
{
    class Tier_2 : BaseMonkey
    {
        public override string Description => "Random Tower Tier 2";
        public override bool DontAddToShop => false;
        public override string DisplayName => "Tier 2";
        protected override string IconName => "Tier2";
        internal override int Index => 2;
        protected override int Order => 2;
        public override ModSettingHotkey Hotkey => BloonsMod.Main.RandomTier2;
    }
}
