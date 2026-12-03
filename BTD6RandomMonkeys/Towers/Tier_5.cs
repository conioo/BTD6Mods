using BTD_Mod_Helper.Api.ModOptions;

namespace RandomMonkeys.Towers
{
    class Tier_5 : BaseMonkey
    {
        public override string Description => "Random Tower Tier 5";
        public override bool DontAddToShop => false;
        public override string DisplayName => "Tier 5";
        protected override string IconName => "Tier5";
        internal override int Index => 5;
        protected override int Order => 5;
        public override ModSettingHotkey Hotkey => BloonsMod.Main.RandomTier5;
    }
}
