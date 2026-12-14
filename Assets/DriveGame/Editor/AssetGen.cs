using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DriveGame.EditorTools
{
    public struct CarDims
    {
        public float length, width, wheelR, wheelW, axleF, axleR, track, colliderBottom, colliderTop;
    }

    /// <summary>Materials, the lean render pipeline, generated meshes and the vehicle / prop prefabs.</summary>
    public static class AssetGen
    {
        public const string MatDir = DGSetup.Root + "/Generated/Materials";
        public const string MeshDir = DGSetup.Root + "/Generated/Meshes";
        public const string PrefabDir = DGSetup.Root + "/Prefabs";
        public const string SettingsDir = DGSetup.Root + "/Settings";

        public static Material Palette, PaletteNight, Unlit, Shadow, Marker, Beam, CarGloss, Particle, Sky;
        public static PhysicsMaterial CarPhysics, PropPhysics;

        static void Dir(string assetDir) { Directory.CreateDirectory(Path.Combine(DGSetup.ProjectDir, assetDir)); }

        // ------------------------------------------------------------------ materials
        static Material GetOrCreateMat(string name, string shaderName)
        {
            Dir(MatDir);
            string path = MatDir + "/" + name + ".mat";
            var shader = Shader.Find(shaderName);
            if (shader == null) throw new System.Exception("Shader not found: " + shaderName);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != shader) m.shader = shader;
            return m;
        }

        static void Opaque(Material m)
        {
            m.SetFloat("_Surface", 0f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_AlphaClip", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.One);
            m.SetFloat("_DstBlend", (float)BlendMode.Zero);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.Zero);
            m.SetFloat("_ZWrite", 1f);
            m.SetOverrideTag("RenderType", "Opaque");
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)RenderQueue.Geometry;
        }

        static void Transparent(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_AlphaClip", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetShaderPassEnabled("DepthOnly", false);
            m.SetShaderPassEnabled("ShadowCaster", false);
        }

        static void Shadows(Material m)
        {
            if (m.HasProperty("_ReceiveShadows")) m.SetFloat("_ReceiveShadows", 1f);
            m.DisableKeyword("_RECEIVE_SHADOWS_OFF");
            m.SetShaderPassEnabled("ShadowCaster", true);
        }

        static void NoShadows(Material m)
        {
            if (m.HasProperty("_ReceiveShadows")) m.SetFloat("_ReceiveShadows", 0f);
            m.EnableKeyword("_RECEIVE_SHADOWS_OFF");
            m.SetShaderPassEnabled("ShadowCaster", false);
        }

        public static string MakeMaterials()
        {
            var day = ArtGen.LoadTexture("Palette_Day");
            var night = ArtGen.LoadTexture("Palette_Night");
            var emis = ArtGen.LoadTexture("Palette_Emission");
            var blob = ArtGen.LoadTexture("BlobShadow");

            Palette = GetOrCreateMat("M_Palette", "Universal Render Pipeline/Simple Lit");
            Opaque(Palette);
            Palette.SetTexture("_BaseMap", day);
            Palette.SetColor("_BaseColor", Color.white);
            Palette.SetFloat("_SpecularHighlights", 1f);   // Simple Lit: 1 = no specular
            Palette.DisableKeyword("_SPECULAR_COLOR");
            Palette.SetFloat("_Smoothness", 0.2f);
            Palette.DisableKeyword("_EMISSION");
            Shadows(Palette);
            Palette.enableInstancing = true;
            EditorUtility.SetDirty(Palette);

            PaletteNight = GetOrCreateMat("M_PaletteNight", "Universal Render Pipeline/Simple Lit");
            Opaque(PaletteNight);
            PaletteNight.SetTexture("_BaseMap", night);
            PaletteNight.SetColor("_BaseColor", Color.white);
            PaletteNight.SetFloat("_SpecularHighlights", 1f);
            PaletteNight.DisableKeyword("_SPECULAR_COLOR");
            PaletteNight.SetTexture("_EmissionMap", emis);
            PaletteNight.SetColor("_EmissionColor", new Color(1.9f, 1.9f, 1.9f, 1f));   // above 1 so lamps and windows bloom
            PaletteNight.EnableKeyword("_EMISSION");
            PaletteNight.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            Shadows(PaletteNight);
            PaletteNight.enableInstancing = true;
            EditorUtility.SetDirty(PaletteNight);

            // glossy paintwork and glass for the cars
            CarGloss = GetOrCreateMat("M_CarGloss", "Universal Render Pipeline/Simple Lit");
            Opaque(CarGloss);
            CarGloss.SetTexture("_BaseMap", day);
            CarGloss.SetColor("_BaseColor", Color.white);
            CarGloss.SetFloat("_SpecularHighlights", 1f);
            CarGloss.SetColor("_SpecColor", new Color(0.55f, 0.57f, 0.6f, 1f));
            CarGloss.EnableKeyword("_SPECULAR_COLOR");
            CarGloss.SetFloat("_Smoothness", 0.82f);
            CarGloss.DisableKeyword("_EMISSION");
            Shadows(CarGloss);
            CarGloss.enableInstancing = true;
            EditorUtility.SetDirty(CarGloss);

            Particle = GetOrCreateMat("M_Particle", "Universal Render Pipeline/Particles/Unlit");
            Transparent(Particle);
            Particle.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(Particle);

            Sky = GetOrCreateMat("M_Sky", "Skybox/Cubemap");
            Sky.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f, 1f));
            Sky.SetFloat("_Exposure", 1f);
            EditorUtility.SetDirty(Sky);

            Unlit = GetOrCreateMat("M_PaletteUnlit", "Universal Render Pipeline/Unlit");
            Opaque(Unlit);
            Unlit.SetTexture("_BaseMap", day);
            Unlit.SetColor("_BaseColor", Color.white);
            Unlit.enableInstancing = true;
            EditorUtility.SetDirty(Unlit);

            Shadow = GetOrCreateMat("M_BlobShadow", "Universal Render Pipeline/Unlit");
            Transparent(Shadow);
            Shadow.SetTexture("_BaseMap", blob);
            Shadow.SetColor("_BaseColor", new Color(0f, 0f, 0f, 0.4f));
            Shadow.renderQueue = (int)RenderQueue.Transparent - 50;
            EditorUtility.SetDirty(Shadow);

            Marker = GetOrCreateMat("M_Marker", "Universal Render Pipeline/Unlit");
            Transparent(Marker);
            Marker.SetTexture("_BaseMap", day);
            Marker.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.38f));
            EditorUtility.SetDirty(Marker);

            Beam = GetOrCreateMat("M_HeadlightBeam", "Universal Render Pipeline/Unlit");
            Transparent(Beam);
            Beam.SetFloat("_Blend", 2f);   // additive
            Beam.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            Beam.SetFloat("_DstBlend", (float)BlendMode.One);
            Beam.SetFloat("_SrcBlendAlpha", (float)BlendMode.Zero);
            Beam.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            Beam.SetTexture("_BaseMap", ArtGen.LoadTexture("Beam"));
            Beam.SetColor("_BaseColor", new Color(1f, 0.9f, 0.68f, 0.5f));
            EditorUtility.SetDirty(Beam);

            CarPhysics = GetOrCreatePhys("PM_Car", 0.02f, 0.02f, 0.05f, PhysicsMaterialCombine.Minimum);
            PropPhysics = GetOrCreatePhys("PM_Prop", 0.5f, 0.6f, 0.15f, PhysicsMaterialCombine.Average);
            AssetDatabase.SaveAssets();
            return "materials ok";
        }

        static PhysicsMaterial GetOrCreatePhys(string name, float dyn, float stat, float bounce, PhysicsMaterialCombine combine)
        {
            Dir(MatDir);
            string path = MatDir + "/" + name + ".physicMaterial";
            var pm = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (pm == null) { pm = new PhysicsMaterial(name); AssetDatabase.CreateAsset(pm, path); }
            pm.dynamicFriction = dyn; pm.staticFriction = stat; pm.bounciness = bounce;
            pm.frictionCombine = combine; pm.bounceCombine = PhysicsMaterialCombine.Minimum;
            EditorUtility.SetDirty(pm);
            return pm;
        }

        public static void LoadMaterials()
        {
            Palette = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Palette.mat");
            PaletteNight = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_PaletteNight.mat");
            Unlit = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_PaletteUnlit.mat");
            Shadow = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_BlobShadow.mat");
            Marker = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Marker.mat");
            Beam = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_HeadlightBeam.mat");
            CarGloss = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_CarGloss.mat");
            Particle = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Particle.mat");
            Sky = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Sky.mat");
            CarPhysics = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(MatDir + "/PM_Car.physicMaterial");
            PropPhysics = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(MatDir + "/PM_Prop.physicMaterial");
        }

        // ------------------------------------------------------------------ lean URP profile used by builds
        static void SetBool(SerializedObject so, string n, bool v) { var p = so.FindProperty(n); if (p != null) p.boolValue = v; }
        static void SetInt(SerializedObject so, string n, int v) { var p = so.FindProperty(n); if (p != null) p.intValue = v; }
        static void SetFloat(SerializedObject so, string n, float v) { var p = so.FindProperty(n); if (p != null) p.floatValue = v; }

        public static RenderPipelineAsset MakeLeanPipeline()
        {
            string pipePath = SettingsDir + "/TurboTrio_LeanURP.asset", rendPath = SettingsDir + "/TurboTrio_LeanRenderer.asset";
            var existing = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(pipePath);
            if (existing != null) { Tune(existing); return existing; }
            RenderPipelineAsset src = QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline : GraphicsSettings.defaultRenderPipeline;
            if (src == null || src.GetType().Name != "UniversalRenderPipelineAsset") return null;
            Dir(SettingsDir);

            var srcSo = new SerializedObject(src);
            var list = srcSo.FindProperty("m_RendererDataList");
            Object srcRenderer = (list != null && list.arraySize > 0) ? list.GetArrayElementAtIndex(0).objectReferenceValue : null;
            Object leanRenderer = null;
            if (srcRenderer != null)
            {
                leanRenderer = Object.Instantiate(srcRenderer);
                leanRenderer.name = "TurboTrio_LeanRenderer";
                var rso = new SerializedObject(leanRenderer);
                var feats = rso.FindProperty("m_RendererFeatures");
                if (feats != null) feats.ClearArray();
                var map = rso.FindProperty("m_RendererFeatureMap");
                if (map != null && map.isArray) map.ClearArray();
                SetInt(rso, "m_RenderingMode", 0);
                SetInt(rso, "m_DepthPrimingMode", 0);
                rso.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.CreateAsset(leanRenderer, rendPath);
            }
            var lean = Object.Instantiate(src);
            lean.name = "TurboTrio_LeanURP";
            AssetDatabase.CreateAsset(lean, pipePath);
            var so = new SerializedObject(lean);
            if (leanRenderer != null)
            {
                var l = so.FindProperty("m_RendererDataList");
                if (l != null) { l.arraySize = 1; l.GetArrayElementAtIndex(0).objectReferenceValue = leanRenderer; }
                SetInt(so, "m_DefaultRendererIndex", 0);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            Tune(lean);
            return lean;
        }

        /// <summary>Soft sun shadows, HDR (for bloom) and anti-aliasing; lower graphics levels scale these down at run time.</summary>
        static void Tune(RenderPipelineAsset pipeline)
        {
            var so = new SerializedObject(pipeline);
            SetBool(so, "m_SupportsHDR", true);
            SetInt(so, "m_MSAA", 2);
            SetFloat(so, "m_RenderScale", 1f);
            SetBool(so, "m_RequireDepthTexture", false);
            SetBool(so, "m_RequireOpaqueTexture", false);
            SetInt(so, "m_MainLightRenderingMode", 1);
            SetBool(so, "m_MainLightShadowsSupported", true);
            SetInt(so, "m_MainLightShadowmapResolution", 2048);
            SetInt(so, "m_ShadowCascadeCount", 2);
            SetFloat(so, "m_Cascade2Split", 0.25f);
            SetInt(so, "m_AdditionalLightsRenderingMode", 0);
            SetBool(so, "m_AdditionalLightShadowsSupported", false);
            SetBool(so, "m_SoftShadowsSupported", true);
            SetFloat(so, "m_ShadowDistance", 60f);
            SetBool(so, "m_SupportsLightCookies", false);
            SetBool(so, "m_MixedLightingSupported", false);
            SetBool(so, "m_UseAdaptivePerformance", false);
            SetBool(so, "m_SupportDataDrivenLensFlare", false);
            SetBool(so, "m_SupportScreenSpaceLensFlare", false);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ mesh assets
        public static Mesh SaveMesh(Mesh m, string name)
        {
            Dir(MeshDir);
            string path = MeshDir + "/" + name + ".asset";
            m.name = name;
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(m, path);
                return m;
            }
            EditorUtility.CopySerialized(m, existing);
            existing.name = name;
            Object.DestroyImmediate(m);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        public static Mesh SaveMesh(MeshBuilder mb, string name) { return SaveMesh(mb.ToMesh(name), name); }

        static readonly Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>();
        public static void ClearCache() { meshCache.Clear(); }

        // ------------------------------------------------------------------ cars
        public static CarDims Dims(CarStyle s)
        {
            var d = new CarDims();
            switch (s)
            {
                case CarStyle.Coupe: d.length = 4.2f; d.width = 1.82f; d.wheelR = 0.34f; d.axleF = 1.32f; d.axleR = -1.32f; d.colliderTop = 1.3f; break;
                case CarStyle.Hatch: d.length = 3.8f; d.width = 1.72f; d.wheelR = 0.31f; d.axleF = 1.2f; d.axleR = -1.2f; d.colliderTop = 1.45f; break;
                case CarStyle.SUV: d.length = 4.5f; d.width = 1.92f; d.wheelR = 0.40f; d.axleF = 1.45f; d.axleR = -1.45f; d.colliderTop = 1.8f; break;
                case CarStyle.Van: d.length = 4.9f; d.width = 1.95f; d.wheelR = 0.36f; d.axleF = 1.6f; d.axleR = -1.7f; d.colliderTop = 2.0f; break;
                case CarStyle.Truck: d.length = 6.6f; d.width = 2.2f; d.wheelR = 0.45f; d.axleF = 2.35f; d.axleR = -2.1f; d.colliderTop = 3.2f; break;
                case CarStyle.Bus: d.length = 9.0f; d.width = 2.45f; d.wheelR = 0.5f; d.axleF = 3.0f; d.axleR = -2.6f; d.colliderTop = 3.0f; break;
                default: d.length = 4.3f; d.width = 1.8f; d.wheelR = 0.33f; d.axleF = 1.36f; d.axleR = -1.36f; d.colliderTop = 1.45f; break;
            }
            d.wheelW = s == CarStyle.Truck || s == CarStyle.Bus ? 0.32f : 0.24f;
            d.track = d.width * 0.5f - 0.13f;
            d.colliderBottom = 0.28f;
            return d;
        }

        /// <summary>Body of a car (everything except the wheels), centred on the ground at the origin, facing +Z.</summary>
        public static void BuildBody(MeshBuilder mb, CarStyle style, int paint, bool stripes) { CarMesh.Build(mb, style, paint, stripes); }

        /// <summary>Wheel along the local X axis.</summary>
        public static void BuildWheel(MeshBuilder mb, float r, float w) { CarMesh.Wheel(mb, r, w); }

        public static Mesh WheelMesh(float r, float w)
        {
            string key = "Wheel_" + Mathf.RoundToInt(r * 100) + "_" + Mathf.RoundToInt(w * 100);
            Mesh m;
            if (meshCache.TryGetValue(key, out m) && m != null) return m;
            var mb = new MeshBuilder();
            BuildWheel(mb, r, w);
            m = SaveMesh(mb, key);
            meshCache[key] = m;
            return m;
        }

        public static Mesh BodyMesh(CarStyle style, int paint, bool stripes)
        {
            string key = "Body_" + style + "_" + paint + (stripes ? "_S" : "");
            Mesh m;
            if (meshCache.TryGetValue(key, out m) && m != null) return m;
            var mb = new MeshBuilder();
            BuildBody(mb, style, paint, stripes);
            m = SaveMesh(mb, key);
            meshCache[key] = m;
            return m;
        }

        /// <summary>Body + wheels merged in one mesh (for parked / decorative cars).</summary>
        public static Mesh StaticCarMesh(CarStyle style, int paint)
        {
            string key = "Static_" + style + "_" + paint;
            Mesh m;
            if (meshCache.TryGetValue(key, out m) && m != null) return m;
            var d = Dims(style);
            var mb = new MeshBuilder();
            BuildBody(mb, style, paint, false);
            var wheel = new MeshBuilder();
            BuildWheel(wheel, d.wheelR, d.wheelW);
            foreach (float z in new[] { d.axleF, d.axleR })
                for (int side = -1; side <= 1; side += 2)
                {
                    mb.SetTransform(new Vector3(side * d.track, d.wheelR, z), Quaternion.identity);
                    mb.Append(wheel);
                }
            mb.ResetTransform();
            m = SaveMesh(mb, key);
            meshCache[key] = m;
            return m;
        }

        public static GameObject NewGO(string name, Transform parent)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        public static MeshRenderer AddMesh(GameObject go, Mesh mesh, Material mat)
        {
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return r;
        }

        static Mesh quadMesh;
        /// <summary>Horizontal unit quad (1 x 1, facing up) with full 0..1 UVs (for the blob shadow).</summary>
        public static Mesh FlatQuad()
        {
            if (quadMesh != null) return quadMesh;
            string path = MeshDir + "/FlatQuad.asset";
            quadMesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (quadMesh != null) return quadMesh;
            var m = new Mesh { name = "FlatQuad" };
            m.SetVertices(new List<Vector3> { new Vector3(-0.5f, 0, -0.5f), new Vector3(0.5f, 0, -0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(-0.5f, 0, 0.5f) });
            m.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            m.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
            m.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            m.RecalculateBounds();
            quadMesh = SaveMesh(m, "FlatQuad");
            return quadMesh;
        }

        public static GameObject AddShadow(Transform parent, float width, float length, float y = 0.03f)
        {
            var go = NewGO("Shadow", parent);
            go.transform.localPosition = new Vector3(0, y, 0);
            go.transform.localScale = new Vector3(width, 1f, length);
            AddMesh(go, FlatQuad(), Shadow);
            return go;
        }

        /// <summary>A static parked car: one merged mesh, a box collider and a blob shadow.</summary>
        public static GameObject StaticCar(Transform parent, CarStyle style, int paint, Vector3 pos, float yaw, string name = "ParkedCar")
        {
            var d = Dims(style);
            var go = NewGO(name, parent);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            AddMesh(go, StaticCarMesh(style, paint), CarGloss);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, (d.colliderBottom + d.colliderTop) * 0.5f, 0);
            bc.size = new Vector3(d.width, d.colliderTop - d.colliderBottom, d.length);
            AddShadow(go.transform, d.width + 0.5f, d.length + 0.6f);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            foreach (Transform c in go.transform) GameObjectUtility.SetStaticEditorFlags(c.gameObject, StaticEditorFlags.BatchingStatic);
            return go;
        }

        /// <summary>Car with separate wheel objects + light objects (used by the player car and traffic).</summary>
        public static GameObject DynamicCarVisual(GameObject root, CarStyle style, int paint, bool stripes, out Transform body, out Transform[] spin, out Transform[] steer, out GameObject brake, out GameObject reverse, out GameObject beams)
        {
            var d = Dims(style);
            var bodyGo = NewGO("Body", root.transform);
            AddMesh(bodyGo, BodyMesh(style, paint, stripes), CarGloss);
            body = bodyGo.transform;

            var spec = CarMesh.For(style);
            Vector3 tail = CarMesh.TailLamp(spec), head = CarMesh.HeadLamp(spec);
            float rearZ = tail.z - 0.02f, frontZ = head.z + 0.02f, lightY = tail.y, lightX = tail.x;
            if (style == CarStyle.Truck) { rearZ = -3.36f; lightY = 0.95f; lightX = 0.85f; }

            brake = NewGO("BrakeLights", bodyGo.transform);
            var bl = new MeshBuilder();
            for (int side = -1; side <= 1; side += 2)
                bl.Box(new Vector3(side * lightX, lightY, rearZ), new Vector3(0.36f, 0.15f, 0.02f), Pal.BrakeGlow);
            AddMesh(brake, SaveMesh(bl, "BrakeGlow_" + style), Unlit);
            brake.SetActive(false);

            reverse = NewGO("ReverseLights", bodyGo.transform);
            var rl = new MeshBuilder();
            for (int side = -1; side <= 1; side += 2)
                rl.Box(new Vector3(side * (lightX - 0.24f), lightY, rearZ - 0.002f), new Vector3(0.12f, 0.1f, 0.02f), Pal.PureWhite);
            AddMesh(reverse, SaveMesh(rl, "ReverseGlow_" + style), Unlit);
            reverse.SetActive(false);

            beams = NewGO("HeadlightBeams", bodyGo.transform);
            var hb = new MeshBuilder();
            for (int side = -1; side <= 1; side += 2)
                hb.Box(new Vector3(side * head.x, head.y, frontZ), new Vector3(0.36f, 0.12f, 0.01f), Pal.Headlight);
            AddMesh(beams, SaveMesh(hb, "HeadGlow_" + style), Unlit);
            var beamGround = NewGO("Beam", beams.transform);
            beamGround.transform.localPosition = new Vector3(0, 0.04f, frontZ + 6f);
            beamGround.transform.localScale = new Vector3(d.width + 1.6f, 1f, 11f);
            AddMesh(beamGround, BeamMesh(), Beam);
            beams.SetActive(false);

            var wheels = NewGO("Wheels", root.transform);
            var wm = WheelMesh(d.wheelR, d.wheelW);
            var spins = new List<Transform>();
            var steers = new List<Transform>();
            string[] names = { "FL", "FR", "RL", "RR" };
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                int side = i % 2 == 0 ? -1 : 1;
                var pivot = NewGO("Wheel" + names[i], wheels.transform);
                pivot.transform.localPosition = new Vector3(side * d.track, d.wheelR, front ? d.axleF : d.axleR);
                var w = NewGO("Tyre", pivot.transform);
                AddMesh(w, wm, CarGloss);
                spins.Add(w.transform);
                if (front) steers.Add(pivot.transform);
            }
            spin = spins.ToArray();
            steer = steers.ToArray();
            AddShadow(root.transform, d.width + 0.5f, d.length + 0.6f);
            return bodyGo;
        }

        static Mesh beamMesh;
        static Mesh BeamMesh()
        {
            if (beamMesh != null) return beamMesh;
            // trapezoid light pool: narrow at the car, wide ahead (unit size, scaled by the transform); UV v = 0 at the car
            var m = new Mesh { name = "HeadlightBeam" };
            m.SetVertices(new List<Vector3> { new Vector3(-0.22f, 0, -0.5f), new Vector3(0.22f, 0, -0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(-0.5f, 0, 0.5f) });
            m.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            m.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
            m.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            m.RecalculateBounds();
            beamMesh = SaveMesh(m, "HeadlightBeam");
            return beamMesh;
        }

        public static BoxCollider AddCarCollider(GameObject go, CarStyle style)
        {
            var d = Dims(style);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, (d.colliderBottom + d.colliderTop) * 0.5f, 0);
            bc.size = new Vector3(d.width, d.colliderTop - d.colliderBottom, d.length);
            return bc;
        }

        // ------------------------------------------------------------------ prefabs
        static GameObject SavePrefab(GameObject go, string name)
        {
            Dir(PrefabDir);
            string path = PrefabDir + "/" + name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        public static Mesh[] PlayerBodies()
        {
            var list = new Mesh[GameData.Paints.Length];
            for (int i = 0; i < list.Length; i++) list[i] = BodyMesh(CarStyle.Coupe, GameData.Paints[i], true);
            return list;
        }

        public static GameObject MakePlayerCar()
        {
            var root = new GameObject("PlayerCar");
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 1200f;
            var col = AddCarCollider(root, CarStyle.Coupe);
            col.sharedMaterial = CarPhysics;
            var ctrl = root.AddComponent<CarController>();
            Transform body; Transform[] spin, steer; GameObject brake, rev, beams;
            DynamicCarVisual(root, CarStyle.Coupe, GameData.Paints[0], true, out body, out spin, out steer, out brake, out rev, out beams);
            var vis = root.AddComponent<CarVisuals>();
            vis.car = ctrl; vis.body = body; vis.spinWheels = spin; vis.steerPivots = steer; vis.wheelRadius = Dims(CarStyle.Coupe).wheelR;
            vis.brakeLights = brake; vis.reverseLights = rev; vis.headlightBeams = beams;
            var input = root.AddComponent<CarPlayerInput>();
            input.car = ctrl;
            var audio = root.AddComponent<CarAudio>();
            audio.car = ctrl;
            ctrl.footprint = new Vector2(1.82f, 4.2f);
            return SavePrefab(root, "PlayerCar");
        }

        public static GameObject MakeCone()
        {
            var root = new GameObject("Cone");
            var mb = new MeshBuilder();
            mb.Box(new Vector3(0, 0.02f, 0), new Vector3(0.44f, 0.04f, 0.44f), Pal.Dark);
            mb.Cylinder(new Vector3(0, 0.18f, 0), Vector3.up, 0.19f, 0.145f, 0.28f, 8, Pal.Cone, Pal.Cone, false);
            mb.Cylinder(new Vector3(0, 0.39f, 0), Vector3.up, 0.145f, 0.11f, 0.14f, 8, Pal.White, Pal.White, false);
            mb.Cylinder(new Vector3(0, 0.6f, 0), Vector3.up, 0.11f, 0.035f, 0.28f, 8, Pal.Cone, Pal.Cone, true);
            AddMesh(root, SaveMesh(mb, "Cone"), Palette);
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 4f;
            rb.linearDamping = 0.3f;
            rb.angularDamping = 0.5f;
            rb.interpolation = RigidbodyInterpolation.None;
            var bc = root.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 0.37f, 0);
            bc.size = new Vector3(0.38f, 0.74f, 0.38f);
            bc.sharedMaterial = PropPhysics;
            return SavePrefab(root, "Cone");
        }
    }
}
