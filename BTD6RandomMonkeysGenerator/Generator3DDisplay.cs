using BTD_Mod_Helper.Api;
using BTD_Mod_Helper.Api.Display;
using BTD_Mod_Helper.Extensions;
using Il2CppAssets.Scripts.Models.Towers;
using Il2CppAssets.Scripts.Simulation.Towers;
using Il2CppAssets.Scripts.Unity.Display;
using Il2CppAssets.Scripts.Unity.UI_New.InGame;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace BTD6RandomMonkeysGenerator
{
    internal sealed class ObjMeshPart
    {
        public Mesh Mesh { get; }
        public Vector3 Pivot { get; }

        public ObjMeshPart(Mesh mesh, Vector3 pivot)
        {
            Mesh = mesh;
            Pivot = pivot;
        }

        public bool IsValid => Mesh != null && !Mesh.WasCollected && Mesh.Pointer != IntPtr.Zero;
    }

    internal sealed class ObjVariantMeshes
    {
        public ObjMeshPart StaticBody { get; }
        public ObjMeshPart RotorGroup { get; }
        public ObjMeshPart SpawnPulse { get; }

        public ObjVariantMeshes(ObjMeshPart staticBody, ObjMeshPart rotorGroup, ObjMeshPart spawnPulse)
        {
            StaticBody = staticBody;
            RotorGroup = rotorGroup;
            SpawnPulse = spawnPulse;
        }

        public bool IsValid =>
            StaticBody != null && StaticBody.IsValid &&
            (RotorGroup == null || RotorGroup.IsValid) &&
            (SpawnPulse == null || SpawnPulse.IsValid);
    }

    internal static class ObjMeshLoader
    {
        private const string GroupStaticBody = "StaticBody";
        private const string GroupRotorGroup = "RotorGroup";
        private const string GroupSpawnPulse = "SpawnPulse";

        private static readonly Dictionary<string, ObjVariantMeshes> VariantCache = new(StringComparer.OrdinalIgnoreCase);

        private sealed class PartBuilder
        {
            public readonly List<Vector3> OutVerts = new(4096);
            public readonly List<Vector2> OutUvs = new(4096);
            public readonly List<Vector3> OutNormals = new(4096);
            public readonly List<int> OutTris = new(16384);
            public readonly Dictionary<(int v, int vt, int vn), int> VertexMap = new(4096);
            public Vector3 Min = new(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            public Vector3 Max = new(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);

            public void TrackBounds(Vector3 p)
            {
                if (p.x < Min.x) Min.x = p.x;
                if (p.y < Min.y) Min.y = p.y;
                if (p.z < Min.z) Min.z = p.z;
                if (p.x > Max.x) Max.x = p.x;
                if (p.y > Max.y) Max.y = p.y;
                if (p.z > Max.z) Max.z = p.z;
            }
        }

        public static ObjVariantMeshes GetOrLoadVariantParts(string objFileName)
        {
            if (string.IsNullOrEmpty(objFileName))
            {
                return null;
            }

            if (VariantCache.TryGetValue(objFileName, out var cached) && cached != null && cached.IsValid)
            {
                return cached;
            }

            var asm = typeof(Main).Assembly;
            string resName = asm.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith(objFileName, StringComparison.OrdinalIgnoreCase));

            if (string.IsNullOrEmpty(resName))
            {
                MelonLogger.Warning($"[MonkeysGenerator] Embedded 3D model '{objFileName}' was not found in assembly resources.");
                return null;
            }

            using var stream = asm.GetManifestResourceStream(resName);
            if (stream == null)
            {
                return null;
            }

            var variant = ParseObjStream(stream, objFileName);
            if (variant != null && variant.IsValid)
            {
                VariantCache[objFileName] = variant;
            }

            return variant;
        }

        private static ObjVariantMeshes ParseObjStream(Stream stream, string objFileName)
        {
            var rawVerts = new List<Vector3>(8000);
            var rawUvs = new List<Vector2>(512);
            var rawNormals = new List<Vector3>(6000);

            var builders = new Dictionary<string, PartBuilder>(StringComparer.OrdinalIgnoreCase);
            string currentGroup = GroupStaticBody;
            PartBuilder activeBuilder = GetOrCreateBuilder(builders, currentGroup);

            var faceIndices = new List<int>(8);

            using var reader = new StreamReader(stream);
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.Length < 2)
                {
                    continue;
                }

                if (line.StartsWith("o ", StringComparison.Ordinal))
                {
                    string objName = line.Substring(2).Trim();
                    currentGroup = NormalizeGroupName(objName);
                    activeBuilder = GetOrCreateBuilder(builders, currentGroup);
                }
                else if (line.StartsWith("v ", StringComparison.Ordinal))
                {
                    var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 4 &&
                        float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) &&
                        float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float y) &&
                        float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float z))
                    {
                        // Mirror X to convert Blender right-handed OBJ coordinates to Unity left-handed coordinates
                        rawVerts.Add(new Vector3(-x, y, z));
                    }
                }
                else if (line.StartsWith("vt ", StringComparison.Ordinal))
                {
                    var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 3 &&
                        float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float u) &&
                        float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float v))
                    {
                        rawUvs.Add(new Vector2(u, v));
                    }
                }
                else if (line.StartsWith("vn ", StringComparison.Ordinal))
                {
                    var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 4 &&
                        float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float nx) &&
                        float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float ny) &&
                        float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float nz))
                    {
                        rawNormals.Add(new Vector3(-nx, ny, nz));
                    }
                }
                else if (line.StartsWith("f ", StringComparison.Ordinal))
                {
                    var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length < 4)
                    {
                        continue;
                    }

                    int polyCount = parts.Length - 1;
                    faceIndices.Clear();
                    for (int i = 0; i < polyCount; i++)
                    {
                        faceIndices.Add(ResolveVertexIndex(
                            parts[i + 1], rawVerts, rawUvs, rawNormals, activeBuilder));
                    }

                    // Fan-triangulate with reversed winding (i0, i2, i1) to match -X handedness flip
                    for (int i = 1; i + 1 < polyCount; i++)
                    {
                        activeBuilder.OutTris.Add(faceIndices[0]);
                        activeBuilder.OutTris.Add(faceIndices[i + 1]);
                        activeBuilder.OutTris.Add(faceIndices[i]);
                    }
                }
            }

            bool hasNormals = rawNormals.Count > 0;
            var staticPart = BuildMeshPart(builders, GroupStaticBody, objFileName, useBoundsPivot: false, hasNormals);
            if (staticPart == null)
            {
                return null;
            }

            var rotorPart = BuildMeshPart(builders, GroupRotorGroup, objFileName, useBoundsPivot: true, hasNormals);
            var pulsePart = BuildMeshPart(builders, GroupSpawnPulse, objFileName, useBoundsPivot: true, hasNormals);
            return new ObjVariantMeshes(staticPart, rotorPart, pulsePart);
        }

        private static string NormalizeGroupName(string rawName)
        {
            if (rawName.StartsWith(GroupRotorGroup, StringComparison.OrdinalIgnoreCase))
            {
                return GroupRotorGroup;
            }

            if (rawName.StartsWith(GroupSpawnPulse, StringComparison.OrdinalIgnoreCase))
            {
                return GroupSpawnPulse;
            }

            return GroupStaticBody;
        }

        private static PartBuilder GetOrCreateBuilder(Dictionary<string, PartBuilder> builders, string groupName)
        {
            if (!builders.TryGetValue(groupName, out var builder))
            {
                builder = new PartBuilder();
                builders[groupName] = builder;
            }

            return builder;
        }

        private static ObjMeshPart BuildMeshPart(
            Dictionary<string, PartBuilder> builders,
            string groupName,
            string objFileName,
            bool useBoundsPivot,
            bool hasNormals)
        {
            if (!builders.TryGetValue(groupName, out var builder) ||
                builder.OutVerts.Count == 0 ||
                builder.OutTris.Count == 0)
            {
                return null;
            }

            Vector3 pivot = Vector3.zero;
            if (useBoundsPivot)
            {
                pivot = (builder.Min + builder.Max) * 0.5f;
                for (int i = 0; i < builder.OutVerts.Count; i++)
                {
                    builder.OutVerts[i] -= pivot;
                }
            }

            var mesh = new Mesh
            {
                name = $"{Path.GetFileNameWithoutExtension(objFileName)}_{groupName}",
                hideFlags = HideFlags.DontUnloadUnusedAsset
            };

            mesh.vertices = new Il2CppStructArray<Vector3>(builder.OutVerts.ToArray());
            mesh.uv = new Il2CppStructArray<Vector2>(builder.OutUvs.ToArray());
            if (hasNormals)
            {
                mesh.normals = new Il2CppStructArray<Vector3>(builder.OutNormals.ToArray());
            }

            mesh.triangles = new Il2CppStructArray<int>(builder.OutTris.ToArray());
            if (!hasNormals)
            {
                mesh.RecalculateNormals();
            }

            mesh.RecalculateBounds();
            return new ObjMeshPart(mesh, pivot);
        }

        private static int ResolveVertexIndex(
            string token,
            List<Vector3> rawVerts,
            List<Vector2> rawUvs,
            List<Vector3> rawNormals,
            PartBuilder builder)
        {
            var segs = token.Split('/');
            int vi = ParseObjIndex(segs, 0, rawVerts.Count);
            int vti = ParseObjIndex(segs, 1, rawUvs.Count);
            int vni = ParseObjIndex(segs, 2, rawNormals.Count);

            var key = (vi, vti, vni);
            if (builder.VertexMap.TryGetValue(key, out int existing))
            {
                return existing;
            }

            Vector3 pos = vi >= 0 && vi < rawVerts.Count ? rawVerts[vi] : Vector3.zero;
            Vector2 uv = vti >= 0 && vti < rawUvs.Count ? rawUvs[vti] : Vector2.zero;
            Vector3 normal = vni >= 0 && vni < rawNormals.Count ? rawNormals[vni] : Vector3.up;

            int idx = builder.OutVerts.Count;
            builder.OutVerts.Add(pos);
            builder.OutUvs.Add(uv);
            builder.OutNormals.Add(normal);
            builder.TrackBounds(pos);
            builder.VertexMap[key] = idx;
            return idx;
        }

        private static int ParseObjIndex(string[] segs, int partIdx, int listCount)
        {
            if (partIdx >= segs.Length || string.IsNullOrEmpty(segs[partIdx]))
            {
                return -1;
            }

            if (!int.TryParse(segs[partIdx], NumberStyles.Integer, CultureInfo.InvariantCulture, out int raw))
            {
                return -1;
            }

            return raw > 0 ? raw - 1 : listCount + raw;
        }
    }

    internal abstract class Generator3DDisplayBase : ModTowerDisplay<MonkeysGenerator>
    {
        internal const string RootObjectName = "MonkeysGenerator3DMesh";
        internal const string BodyContainerName = "BodyContainer";
        internal const string StaticBodyName = "StaticBody";
        internal const string RotorPivotName = "RotorPivot";
        internal const string RotorGroupName = "RotorGroup";
        internal const string PulsePivotName = "PulsePivot";
        internal const string SpawnPulseName = "SpawnPulse";

        public override string BaseDisplay => GetDisplay(TowerType.EngineerMonkey, 1, 0, 0);

        protected abstract string ObjFileName { get; }

        public override void ModifyDisplayNode(UnityDisplayNode node)
        {
            if (node == null || !Settings.UseCustom3DModel)
            {
                return;
            }

            try
            {
                var variant = ObjMeshLoader.GetOrLoadVariantParts(ObjFileName);
                var atlasTex = ModContent.GetTexture<Main>("Generator3DAtlas");
                if (variant == null || !variant.IsValid || atlasTex == null)
                {
                    MelonLogger.Warning($"[MonkeysGenerator] Missing custom 3D mesh '{ObjFileName}' or Generator3DAtlas texture; keeping base display.");
                    return;
                }

                atlasTex.hideFlags = HideFlags.DontUnloadUnusedAsset;

                var staleRoot = node.transform.Find(RootObjectName);
                if (staleRoot != null)
                {
                    UnityEngine.Object.DestroyImmediate(staleRoot.gameObject);
                }

                // Grab template BTD6 material shader before disabling vanilla renderers
                Material baseMat = null;
                var existingRenderers = node.GetRenderers<Renderer>(true);
                if (existingRenderers != null)
                {
                    foreach (var r in existingRenderers)
                    {
                        if (r == null) continue;
                        if (baseMat == null && (r.sharedMaterial != null || r.material != null))
                        {
                            baseMat = r.sharedMaterial ?? r.material;
                        }

                        r.enabled = false;
                        if (r.gameObject != node.gameObject)
                        {
                            r.gameObject.SetActive(false);
                        }
                    }
                }

                if (node.animationComponent != null)
                {
                    node.animationComponent.enabled = false;
                }

                int towersLayer = LayerMask.NameToLayer("Towers");
                int layer = towersLayer >= 0 ? towersLayer : node.gameObject.layer;

                var rootGo = CreateChild(node.transform, RootObjectName, Vector3.zero, Vector3.one, layer);
                var bodyContainerGo = CreateChild(rootGo.transform, BodyContainerName, Vector3.zero, Vector3.one, layer);

                var renderers = new List<Renderer>(3);
                var layers = new List<int>(3);

                var staticFilter = AttachMeshPart(
                    bodyContainerGo.transform, StaticBodyName, variant.StaticBody, Vector3.zero, Vector3.one,
                    layer, baseMat, atlasTex, renderers, layers);

                if (variant.RotorGroup != null)
                {
                    var rotorPivot = CreateChild(bodyContainerGo.transform, RotorPivotName, variant.RotorGroup.Pivot, Vector3.one, layer);
                    AttachMeshPart(
                        rotorPivot.transform, RotorGroupName, variant.RotorGroup, Vector3.zero, Vector3.one,
                        layer, baseMat, atlasTex, renderers, layers);
                }

                if (variant.SpawnPulse != null)
                {
                    var pulsePivot = CreateChild(rootGo.transform, PulsePivotName, variant.SpawnPulse.Pivot, Vector3.one, layer);
                    AttachMeshPart(
                        pulsePivot.transform, SpawnPulseName, variant.SpawnPulse, Vector3.zero, Vector3.zero,
                        layer, baseMat, atlasTex, renderers, layers);
                }

                node.meshComponent = staticFilter;
                node.genericRenderers = new Il2CppReferenceArray<Renderer>(renderers.ToArray());
                node.genericRendererLayers = new Il2CppStructArray<int>(layers.ToArray());
                node.RecalculateGenericRenderers();

                if (node.genericRenderers == null || node.genericRenderers.Length == 0)
                {
                    node.genericRenderers = new Il2CppReferenceArray<Renderer>(renderers.ToArray());
                    node.genericRendererLayers = new Il2CppStructArray<int>(layers.ToArray());
                }

                MelonLogger.Msg($"[MonkeysGenerator] Loaded custom Blender 3D display '{ObjFileName}'.");
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[MonkeysGenerator] Failed applying custom 3D mesh '{ObjFileName}': {ex}");
            }
        }

        private static GameObject CreateChild(Transform parent, string name, Vector3 localPos, Vector3 localScale, int layer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = localScale;
            go.layer = layer;
            return go;
        }

        private static MeshFilter AttachMeshPart(
            Transform parent,
            string name,
            ObjMeshPart part,
            Vector3 localPos,
            Vector3 initialScale,
            int layer,
            Material baseMat,
            Texture2D atlasTex,
            List<Renderer> renderers,
            List<int> layers)
        {
            var go = CreateChild(parent, name, localPos, initialScale, layer);

            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = part.Mesh;

            var renderer = go.AddComponent<MeshRenderer>();
            var customMat = baseMat != null ? new Material(baseMat) : new Material(Shader.Find("Standard"));
            customMat.hideFlags = HideFlags.DontUnloadUnusedAsset;
            customMat.mainTexture = atlasTex;
            renderer.sharedMaterial = customMat;

            if (baseMat == null)
            {
                renderer.ApplyOutlineShader();
            }

            go.layer = layer;
            renderer.SetMainTexture(atlasTex);
            renderer.SetOutlineColor(Color.clear);

            if (renderer.material != null)
            {
                var mat = renderer.material;
                mat.hideFlags = HideFlags.DontUnloadUnusedAsset;
                if (mat.HasProperty("_OutlineWidth"))
                {
                    mat.SetFloat("_OutlineWidth", 0f);
                }

                if (mat.HasProperty("_Outline"))
                {
                    mat.SetFloat("_Outline", 0f);
                }

                renderer.sharedMaterial = mat;
            }

            renderers.Add(renderer);
            layers.Add(layer);
            return filter;
        }
    }

    internal class MonkeysGeneratorBaseDisplay : Generator3DDisplayBase
    {
        protected override string ObjFileName => "MonkeysGenerator_Base.obj";

        public override bool UseForTower(params int[] tiers)
        {
            if (IsParagon(tiers))
            {
                return false;
            }

            if (tiers == null || tiers.Length < 3)
            {
                return true;
            }

            return Math.Max(tiers[0], Math.Max(tiers[1], tiers[2])) < 3;
        }
    }

    internal class MonkeysGeneratorTopDisplay : Generator3DDisplayBase
    {
        protected override string ObjFileName => "MonkeysGenerator_Top.obj";

        public override bool UseForTower(params int[] tiers)
        {
            return !IsParagon(tiers) &&
                   tiers != null &&
                   tiers.Length >= 3 &&
                   tiers[0] >= 3 &&
                   tiers[0] >= tiers[1] &&
                   tiers[0] >= tiers[2];
        }
    }

    internal class MonkeysGeneratorMidDisplay : Generator3DDisplayBase
    {
        protected override string ObjFileName => "MonkeysGenerator_Mid.obj";

        public override bool UseForTower(params int[] tiers)
        {
            return !IsParagon(tiers) &&
                   tiers != null &&
                   tiers.Length >= 3 &&
                   tiers[1] >= 3 &&
                   tiers[1] > tiers[0] &&
                   tiers[1] >= tiers[2];
        }
    }

    internal class MonkeysGeneratorBotDisplay : Generator3DDisplayBase
    {
        protected override string ObjFileName => "MonkeysGenerator_Bot.obj";

        public override bool UseForTower(params int[] tiers)
        {
            return !IsParagon(tiers) &&
                   tiers != null &&
                   tiers.Length >= 3 &&
                   tiers[2] >= 3 &&
                   tiers[2] > tiers[0] &&
                   tiers[2] > tiers[1];
        }
    }

    internal class MonkeysGeneratorParagonDisplay : Generator3DDisplayBase
    {
        protected override string ObjFileName => "MonkeysGenerator_Paragon.obj";

        public override bool UseForTower(params int[] tiers)
        {
            return IsParagon(tiers);
        }
    }

    internal static class GeneratorAnimationManager
    {
        private sealed class ActiveBurst
        {
            public float Remaining;
            public float Duration;
        }

        private const float DefaultBuildDuration = 0.85f;
        private const float UpgradePopDuration = 0.45f;

        private static readonly Dictionary<uint, ActiveBurst> ActiveBursts = new();
        private static readonly List<uint> KeysBuffer = new();
        private static float elapsedTime;
        private static string cachedGeneratorId;

        public static void Clear()
        {
            ActiveBursts.Clear();
            KeysBuffer.Clear();
            elapsedTime = 0f;
        }

        public static void TriggerBuildAnimation(uint generatorDataId, float duration = DefaultBuildDuration)
        {
            if (generatorDataId == 0u || duration <= 0f)
            {
                return;
            }

            ActiveBursts[generatorDataId] = new ActiveBurst
            {
                Remaining = duration,
                Duration = duration
            };
        }

        public static void OnTowerCreatedOrUpgraded(Tower tower)
        {
            if (!IsGeneratorTower(tower))
            {
                return;
            }

            MonkeysGenerator.DisableTowerRotation(tower.towerModel);
            tower.Rotation = 0f;
            TriggerBuildAnimation(tower.Id.data, UpgradePopDuration);
        }

        public static void Update(float rawDeltaTime)
        {
            if (rawDeltaTime <= 0f || !Settings.UseCustom3DModel)
            {
                return;
            }

            var inGame = InGame.instance;
            var sim = inGame?.bridge?.Simulation;
            var towerManager = sim?.towerManager;
            if (inGame == null || sim == null || towerManager == null || sim.factory == null)
            {
                return;
            }

            float dt = Math.Min(rawDeltaTime, 0.05f);
            elapsedTime += dt;

            string generatorId = GetGeneratorId();
            if (string.IsNullOrEmpty(generatorId))
            {
                return;
            }

            var towers = towerManager.GetTowers();
            if (towers == null)
            {
                return;
            }

            foreach (var tower in towers.AsIEnumerable())
            {
                if (tower == null || tower.IsDestroyed || tower.towerModel?.baseId != generatorId)
                {
                    continue;
                }

                if (Mathf.Abs(tower.Rotation) > 0.001f)
                {
                    tower.Rotation = 0f;
                }

                var node = TowerExt.GetUnityDisplayNode(tower);
                if (node == null || node.WasCollected)
                {
                    continue;
                }

                var root = node.transform.Find(Generator3DDisplayBase.RootObjectName);
                if (root == null)
                {
                    continue;
                }

                root.localScale = Vector3.one;

                uint towerId = tower.Id.data;
                bool isBuilding = false;
                float t = 1f;

                if (ActiveBursts.TryGetValue(towerId, out var burst))
                {
                    float nextRemaining = burst.Remaining - dt;
                    if (nextRemaining > 0f)
                    {
                        isBuilding = true;
                        t = 1f - Mathf.Clamp01(nextRemaining / burst.Duration);
                    }
                    else
                    {
                        // Final frame completes animation cleanly back to idle pose
                        isBuilding = false;
                    }
                }

                AnimateTowerNode(root, towerId, dt, isBuilding, t);
            }

            if (ActiveBursts.Count > 0)
            {
                KeysBuffer.Clear();
                foreach (var key in ActiveBursts.Keys)
                {
                    KeysBuffer.Add(key);
                }

                for (int i = 0; i < KeysBuffer.Count; i++)
                {
                    uint id = KeysBuffer[i];
                    var burst = ActiveBursts[id];
                    burst.Remaining -= dt;
                    if (burst.Remaining <= 0f)
                    {
                        ActiveBursts.Remove(id);
                    }
                }
            }
        }

        private static void AnimateTowerNode(Transform root, uint towerId, float dt, bool isBuilding, float t)
        {
            float phase = (towerId * 0.73f) % (Mathf.PI * 2f);

            var bodyContainer = root.Find(Generator3DDisplayBase.BodyContainerName);
            if (bodyContainer != null)
            {
                if (isBuilding)
                {
                    ApplySquashStretchScale(bodyContainer, t);
                }
                else
                {
                    bodyContainer.localScale = Vector3.one;
                }

                var rotorTransform = bodyContainer
                    .Find(Generator3DDisplayBase.RotorPivotName)?
                    .Find(Generator3DDisplayBase.RotorGroupName);

                if (rotorTransform != null)
                {
                    float idleBob = Mathf.Sin(elapsedTime * 2.6f + phase) * 0.45f;
                    float spinSpeed = 75f;
                    float burstLift = 0f;

                    if (isBuilding)
                    {
                        float pulseEnvelope = Mathf.Sin(t * Mathf.PI);
                        spinSpeed += 640f * pulseEnvelope;
                        burstLift = 2.4f * pulseEnvelope;
                    }

                    rotorTransform.Rotate(0f, spinSpeed * dt, 0f, Space.Self);
                    rotorTransform.localPosition = new Vector3(0f, idleBob + burstLift, 0f);
                }
            }

            var pulseTransform = root
                .Find(Generator3DDisplayBase.PulsePivotName)?
                .Find(Generator3DDisplayBase.SpawnPulseName);

            if (pulseTransform != null)
            {
                var pulseRenderer = pulseTransform.GetComponent<MeshRenderer>();
                if (isBuilding)
                {
                    if (pulseRenderer != null && !pulseRenderer.enabled)
                    {
                        pulseRenderer.enabled = true;
                    }

                    float expand = 1f - Mathf.Pow(1f - t, 2.2f);
                    float ringRadius = Mathf.Lerp(0.32f, 1.78f, expand);
                    float ringHeight = t < 0.75f
                        ? Mathf.Lerp(1.25f, 0.85f, t / 0.75f)
                        : Mathf.Lerp(0.85f, 0.001f, (t - 0.75f) / 0.25f);

                    pulseTransform.localScale = new Vector3(ringRadius, ringHeight, ringRadius);
                }
                else
                {
                    if (pulseRenderer != null && pulseRenderer.enabled)
                    {
                        pulseRenderer.enabled = false;
                    }
                    pulseTransform.localScale = Vector3.zero;
                }
            }
        }

        private static void ApplySquashStretchScale(Transform bodyContainer, float t)
        {
            float sy;
            float sxz;

            if (t < 0.22f)
            {
                float u = Mathf.Sin((t / 0.22f) * Mathf.PI * 0.5f);
                sy = Mathf.Lerp(1f, 0.86f, u);
                sxz = Mathf.Lerp(1f, 1.10f, u);
            }
            else if (t < 0.55f)
            {
                float u = 0.5f * (1f - Mathf.Cos(((t - 0.22f) / 0.33f) * Mathf.PI));
                sy = Mathf.Lerp(0.86f, 1.22f, u);
                sxz = Mathf.Lerp(1.10f, 0.90f, u);
            }
            else
            {
                float u = (t - 0.55f) / 0.45f;
                float smooth = 0.5f * (1f - Mathf.Cos(u * Mathf.PI));
                float settleDip = -0.07f * Mathf.Sin(u * Mathf.PI);
                sy = Mathf.Lerp(1.22f, 1f, smooth) + settleDip;
                sxz = Mathf.Lerp(0.90f, 1f, smooth) - settleDip * 0.5f;
            }

            bodyContainer.localScale = new Vector3(sxz, sy, sxz);
        }

        private static bool IsGeneratorTower(Tower tower)
        {
            string generatorId = GetGeneratorId();
            return !string.IsNullOrEmpty(generatorId) &&
                   tower?.towerModel?.baseId == generatorId &&
                   !tower.IsDestroyed;
        }

        private static string GetGeneratorId()
        {
            if (string.IsNullOrEmpty(cachedGeneratorId))
            {
                cachedGeneratorId = ModContent.GetInstance<MonkeysGenerator>()?.Id;
            }

            return cachedGeneratorId;
        }
    }
}
