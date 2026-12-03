using System;
using BTD_Mod_Helper.Api.Display;
using BTD_Mod_Helper.Extensions;
using Il2CppAssets.Scripts.Unity.Display;

namespace RandomMonkeys.Display
{
    class RandomDisplay : ModDisplay
    {
        public override string BaseDisplay => "ad073d9875ec542458cf4eae79f3f29c";

        public override void ModifyDisplayNode(UnityDisplayNode node)
        {
            var renderers = node.GetMeshRenderers();
            if (renderers.Count == 0)
            {
                return;
            }

            int targetIndex = 0;
            if (renderers.Count > 1 &&
                !renderers[1].name.Contains("Shadow", StringComparison.OrdinalIgnoreCase) &&
                renderers[1].sharedMaterial?.mainTexture != null)
            {
                targetIndex = 1;
            }
            else
            {
                for (int i = 0; i < renderers.Count; i++)
                {
                    if (!renderers[i].name.Contains("Shadow", StringComparison.OrdinalIgnoreCase) &&
                        renderers[i].sharedMaterial?.mainTexture != null)
                    {
                        targetIndex = i;
                        break;
                    }
                }
            }

            SetMeshTexture(node, "RandomDisplay", targetIndex);
        }
    }
}
