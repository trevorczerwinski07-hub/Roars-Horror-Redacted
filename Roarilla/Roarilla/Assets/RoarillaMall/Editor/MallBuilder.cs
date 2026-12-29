using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roarilla.Mall
{
    /// <summary>Menu: Roarilla > Build Abandoned Mall. Makes the textures, models, lighting, player and scene.</summary>
    public static class MallBuilder
    {
        const string Root = "Assets/RoarillaMall", Gen = Root + "/Generated", ScenePath = Root + "/AbandonedMall.unity";
        const string Title = "Building the abandoned mall";
        /// <summary>Goes up with every update, so Unity can tell when the mall in the scene is older than the files.</summary>
        public const string Version = "16"; public const string Stamp = Gen + "/BuiltVersion.txt";

        [MenuItem("Roarilla/Build Abandoned Mall", false, 1)]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Stop Play mode first, then build the mall."); return; }
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorUtility.DisplayDialog("Unity is still loading", "Unity has not finished loading the newest Roarilla files yet. A window will pop up when they are ready.", "OK"); return; }
            Shader shader = Shader.Find("Roarilla/Mall");
            if (shader == null || Shader.Find("Roarilla/Cosmetic") == null || Shader.Find("Roarilla/Screen") == null || Shader.Find("Roarilla/Monster") == null || Shader.Find("Roarilla/Fear") == null || Shader.Find("Roarilla/Blood") == null) { Debug.LogError("A Roarilla shader is missing. Is Assets/RoarillaMall/Shaders still there?"); return; }
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                if (!AssetDatabase.IsValidFolder(Gen)) AssetDatabase.CreateFolder(Root, "Generated");
                EditorUtility.DisplayProgressBar(Title, "Building walls, shops, signs and props...", .05f);
                var map = new MallMap(); map.Build();
                EditorUtility.DisplayProgressBar(Title, "Painting textures...", .15f);
                Dictionary<string, Material> mats = Materials(shader, map);
                map.g.Light(p => EditorUtility.DisplayProgressBar(Title, "Working out the lighting...", .4f + .4f * p));
                EditorUtility.DisplayProgressBar(Title, "Putting the scene together...", .85f);
                Scene(map, mats);
                File.WriteAllText(Stamp, Version); MallUpdate.Check();
                Debug.Log("The abandoned mall is ready. Version " + Version + ". Press Play to try it, or build it to your headset. Scene: " + ScenePath);
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        // ------------------------------------------------------------ textures and materials
        static Dictionary<string, Material> Materials(Shader shader, MallMap map)
        {
            Dictionary<string, MallTextures.Tex> all = MallTextures.All(); all["Halo"] = MallTextures.Halos(map.g.halos); all["MonsterSkin"] = MonsterModel.SkinSheet(); all["MonsterHair"] = MonsterModel.HairSheet(); all["Blood"] = MonsterModel.BloodSheet(); all["ServiceWall"] = ServiceTextures.Wall(); all["ServiceFloor"] = ServiceTextures.Floor(); all["ServiceCeil"] = ServiceTextures.Ceil();
            foreach (KeyValuePair<string, MallTextures.Tex> k in all)
            {
                var t = new Texture2D(k.Value.size, k.Value.tall > 0 ? k.Value.tall : k.Value.size, TextureFormat.RGBA32, false); t.SetPixels32(k.Value.px); t.Apply();
                File.WriteAllBytes(Gen + "/" + k.Key + ".png", t.EncodeToPNG()); Object.DestroyImmediate(t);
            }
            AssetDatabase.Refresh();
            foreach (KeyValuePair<string, MallTextures.Tex> k in all)
            {
                var im = AssetImporter.GetAtPath(Gen + "/" + k.Key + ".png") as TextureImporter; if (im == null) continue;
                im.wrapMode = k.Value.clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; im.mipmapEnabled = true; im.anisoLevel = 4; im.filterMode = FilterMode.Trilinear;
                im.maxTextureSize = 2048; im.sRGBTexture = true; im.alphaSource = k.Value.alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; if (k.Key == "Blood") im.sRGBTexture = false; if (k.Key == "MonsterHair") { im.mipMapsPreserveCoverage = true; im.alphaTestReferenceValue = .45f; } im.SaveAndReimport();
            }
            var d = new Dictionary<string, Material>();
            foreach (string n in new[] { "Floor", "Plaster", "Brick", "Ceiling", "Concrete", "Shutter", "Wood", "Metal", "Card", "Paint", "Tile", "Carpet", "Glow", "Stone", "Plush", "Fiber", "Plastic", "Gloss", "Wallpaper", "Velvet", "Marble", "Led", "Label", "Peg", "Cloth", "Machine", "Polish", "Bark", "Terrazzo", "CineCarpet", "ServiceWall", "ServiceFloor", "ServiceCeil" }) d[n] = Mat(shader, n, n, 0);
            for (int i = 1; i <= 6; i++) { string p = PhotoPath(i); var im = AssetImporter.GetAtPath(p) as TextureImporter; if (im == null) { Debug.LogWarning("There is no picture for screen " + i + ". Put one at " + p + " and build the mall again."); } else { im.wrapMode = TextureWrapMode.Clamp; im.maxTextureSize = 1024; im.mipmapEnabled = true; im.SaveAndReimport(); } d["Photo" + i] = Mat(shader, "Photo" + i, null, MallMap.Works(i - 1) ? 5 : 4); d["Photo" + i].mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(p); }
            d["GlowFlicker"] = Mat(shader, "GlowFlicker", "Glow", 6);
            Material m = d["Leaf"] = Mat(shader, "Leaf", "Leaf", 0); m.EnableKeyword("_CLIP"); m.SetFloat("_Cull", 0); m.renderQueue = (int)RenderQueue.AlphaTest;
            Blend(d["Decal"] = Mat(shader, "Decal", "Decal", 0), BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, 2900); d["Decal"].SetFloat("_Off", -1);
            foreach (string n in new[] { "Graffiti", "Poster" }) { Blend(d[n] = Mat(shader, n, n, 0), BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, 2905); d[n].SetFloat("_Off", -1); }
            d["Cos"] = Mat(Shader.Find("Roarilla/Cosmetic"), "Cosmetics", "Cosmetic", 0);
            Blend(d["Water"] = Mat(shader, "Water", "Water", 0), BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, 2890);
            Blend(d["Glass"] = Mat(shader, "Glass", "Glass", 0), BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, 3050); d["Glass"].SetFloat("_Cull", 0);
            Blend(d["Beam"] = Mat(shader, "Beam", "Glow", 2), BlendMode.One, BlendMode.One, 3100);
            Blend(d["Dust"] = Mat(shader, "Dust", "Shaft", 7), BlendMode.SrcAlpha, BlendMode.One, 3110); d["Dust"].SetFloat("_Cull", 0);
            d["Neon"] = Mat(shader, "Neon", "Glow", 8); d["NeonFlicker"] = Mat(shader, "NeonFlicker", "Glow", 9);
            Blend(d["Halo"] = Mat(shader, "Halo", "Halo", 10), BlendMode.One, BlendMode.One, 3060); Blend(d["HaloFlicker"] = Mat(shader, "HaloFlicker", "Halo", 11), BlendMode.One, BlendMode.One, 3060);
            Blend(d["Stain"] = Mat(shader, "Stain", "Stain", 0), BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, 2895); d["Stain"].SetFloat("_Off", -1);
            Blend(d["Snow"] = Mat(shader, "Snow", "Shaft", 12), BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, 2950); d["Snow"].SetFloat("_Cull", 0);
            d["Sky"] = Mat(shader, "Sky", "Sky", 3);
            Blend(d["Moon"] = Mat(shader, "Moon", "Moon", 3), BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, 2800);
            d["Lit"] = Mat(shader, "Lit", "Label", 3); d["Touch"] = Mat(Shader.Find("Roarilla/Screen"), "Touch screen", null, 0); d["Touch"].renderQueue = (int)RenderQueue.Transparent + 20;
            Shader mon = Shader.Find("Roarilla/Monster"); d["Monster"] = Mat(mon, "Monster", "MonsterSkin", 0); d["Monster"].DisableKeyword("_HAIR"); d["MonsterHair"] = Mat(mon, "MonsterHair", "MonsterHair", 0); d["MonsterHair"].EnableKeyword("_HAIR"); d["MonsterHair"].SetFloat("_Hair", 1); d["MonsterHair"].SetFloat("_Cull", 0); d["MonsterHair"].renderQueue = (int)RenderQueue.AlphaTest;
            d["MonsterLit"] = Mat(mon, "MonsterLit", "MonsterSkin", 0); d["MonsterLit"].DisableKeyword("_HAIR"); d["MonsterHairLit"] = Mat(mon, "MonsterHairLit", "MonsterHair", 0); d["MonsterHairLit"].EnableKeyword("_HAIR"); d["MonsterHairLit"].SetFloat("_Hair", 1); d["MonsterHairLit"].SetFloat("_Cull", 0); d["MonsterHairLit"].renderQueue = (int)RenderQueue.AlphaTest; foreach (string n in new[] { "MonsterLit", "MonsterHairLit" }) { d[n].SetColor("_Room", new Color(1.0f, .90f, .74f, 1)); d[n].SetColor("_Cold", new Color(.010f, .012f, .016f, 1)); }
            d["Fear"] = Mat(Shader.Find("Roarilla/Fear"), "Fear", null, 0); d["Fear"].renderQueue = (int)RenderQueue.Overlay; d["Blood"] = Mat(Shader.Find("Roarilla/Blood"), "Blood", "Blood", 0); d["Blood"].renderQueue = (int)RenderQueue.Overlay + 1;
            d["Screen"] = Mat(shader, "Screen", "Glow", 3); d["Screen"].SetFloat("_Bright", 1.1f);
            foreach (Material x in d.Values) EditorUtility.SetDirty(x);
            AssetDatabase.SaveAssets(); return d;
        }

        /// <summary>The pictures on the cinema screens. Swap a file here and build again to change one.</summary>
        static string PhotoPath(int i) { return Root + "/Photos/Screen Photo " + i + ".png"; }

        static Material Mat(Shader s, string name, string tex, float mode)
        {
            string p = Gen + "/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, p); }
            m.shader = s; if (tex != null) m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Gen + "/" + tex + ".png"); if (m.HasProperty("_Mode")) m.SetFloat("_Mode", mode); m.renderQueue = (int)RenderQueue.Geometry; return m;
        }
        static void Blend(Material m, BlendMode a, BlendMode b, int queue) { m.SetFloat("_Src", (float)a); m.SetFloat("_Dst", (float)b); m.SetFloat("_ZW", 0); m.renderQueue = queue; m.SetOverrideTag("RenderType", "Transparent"); }

        // ------------------------------------------------------------ models
        static Mesh ToMesh(MeshBuf b, string name, bool collider)
        {
            var m = new Mesh { name = name, indexFormat = b.v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(b.v);
            if (!collider)
            {
                m.SetNormals(b.n); m.SetUVs(0, b.uv); m.SetUVs(1, b.tint); var c = new Color32[b.v.Count];
                for (int i = 0; i < c.Length; i++) { Color l = b.light[i]; c[i] = new Color32(Pack(l.r), Pack(l.g), Pack(l.b), Pack(l.a)); }
                m.SetColors(c);
            }
            m.SetTriangles(b.t, 0); m.RecalculateBounds(); return m;
        }
        // square root keeps detail in the dark areas; the shader undoes it
        static byte Pack(float v) { return (byte)Mathf.RoundToInt(Mathf.Sqrt(Mathf.Clamp01(v)) * 255); }

        static GameObject Show(string name, Mesh mesh, Material mat, Transform parent)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return go;
        }

        // ------------------------------------------------------------ scene
        static Quaternion Rot(Xf f) { return Quaternion.LookRotation(f.z, f.y); }

        static void Scene(MallMap map, Dictionary<string, Material> mats)
        {
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string store = Gen + "/MallMeshes.asset"; AssetDatabase.DeleteAsset(store); var holder = ScriptableObject.CreateInstance<MallMeshes>(); AssetDatabase.CreateAsset(holder, store);
            System.Func<Mesh, Mesh> keep = m => { AssetDatabase.AddObjectToAsset(m, holder); return m; };
            // the cinema and the one under it are saved in their own files, so none gets too big for GitHub
            var holder3 = ScriptableObject.CreateInstance<MallMeshes>(); AssetDatabase.DeleteAsset(Gen + "/UnderMeshes.asset"); AssetDatabase.CreateAsset(holder3, Gen + "/UnderMeshes.asset");
            string store2 = Gen + "/CinemaMeshes.asset"; AssetDatabase.DeleteAsset(store2); var holder2 = ScriptableObject.CreateInstance<MallMeshes>(); AssetDatabase.CreateAsset(holder2, store2); System.Func<string, Mesh, Mesh> file = (z, m) => { AssetDatabase.AddObjectToAsset(m, z.StartsWith("Cin") ? holder2 : z.StartsWith("Und") ? holder3 : holder); return m; };

            var root = new GameObject("Abandoned Mall").transform; var zones = new Dictionary<string, Transform>();
            System.Func<string, Transform> zone = z => { Transform t; if (!zones.TryGetValue(z, out t)) { t = new GameObject(z).transform; t.SetParent(root, false); zones[z] = t; } return t; };
            var films = new Renderer[2]; foreach (KeyValuePair<string, MeshBuf> k in map.g.bufs) { GameObject o = Show(k.Value.mat, file(k.Value.zone, ToMesh(k.Value, k.Key, false)), mats[k.Value.mat], zone(k.Value.zone)); if (k.Value.mat == "Photo1") films[0] = o.GetComponent<Renderer>(); if (k.Value.mat == "Photo4") films[1] = o.GetComponent<Renderer>(); }
            foreach (KeyValuePair<string, MeshBuf> k in map.g.cols) { if (k.Value.v.Count == 0) continue; var go = new GameObject("Solid"); go.transform.SetParent(zone(k.Value.zone), false); go.AddComponent<MeshCollider>().sharedMesh = file(k.Value.zone, ToMesh(k.Value, k.Key, true)); }
            var under = new GameObject("Safety floor"); under.transform.SetParent(root, false); var bc = under.AddComponent<BoxCollider>(); bc.center = new Vector3(0, -1.03f, 0); bc.size = new Vector3(130, 2, 130); var under2 = under.AddComponent<BoxCollider>(); under2.center = new Vector3(-85, -17, 0); under2.size = new Vector3(90, 2, 90);

            // look of the scene
            RenderSettings.skybox = null; RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.10f, .13f, .18f); RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            var moon = new GameObject("Moonlight (for monsters and items)").AddComponent<Light>(); moon.type = LightType.Directional; moon.color = new Color(.6f, .75f, 1f); moon.intensity = .35f; moon.shadows = LightShadows.None; moon.transform.rotation = Quaternion.LookRotation(map.g.moonDir * -1f, Vector3.up);
            Dust(root, mats["Dust"]);

            // spawn point and player
            var spawn = new GameObject("Spawn Point").transform; spawn.SetPositionAndRotation(map.spawn.p, Rot(map.spawn));
            var rigGo = new GameObject("Gorilla Player") { layer = 2 }; rigGo.transform.position = map.spawn.p; var rb = rigGo.AddComponent<Rigidbody>(); rb.mass = 1; rb.freezeRotation = true; var rig = rigGo.AddComponent<GorillaRig>();
            var cam = new GameObject("Head Camera") { layer = 2, tag = "MainCamera" }; cam.transform.SetParent(rigGo.transform, false); cam.transform.localPosition = new Vector3(0, 1.2f, 0); cam.transform.rotation = Rot(map.spawn); var c = cam.AddComponent<Camera>(); c.nearClipPlane = .03f; c.farClipPlane = 150; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(.02f, .03f, .06f); c.fieldOfView = 75; cam.AddComponent<AudioListener>();
            var body = new GameObject("Body") { layer = 2 }; body.transform.SetParent(rigGo.transform, false); body.transform.localPosition = new Vector3(0, .8f, 0); var cap = body.AddComponent<CapsuleCollider>(); cap.radius = .18f; cap.height = .62f;
            Transform lh = Show("Left Hand", keep(ToMesh(GorillaModel.Paw(true, .15f), "Left paw", false)), mats["Cos"], rigGo.transform).transform, rh = Show("Right Hand", keep(ToMesh(GorillaModel.Paw(false, .15f), "Right paw", false)), mats["Cos"], rigGo.transform).transform; lh.localPosition = new Vector3(-.2f, .8f, .2f); rh.localPosition = new Vector3(.2f, .8f, .2f);
            rig.head = cam.transform; rig.leftHand = lh; rig.rightHand = rh; rig.body = cap; rig.spawnPoint = spawn;

            // computer
            var pcGo = new GameObject("Room Code Computer"); pcGo.transform.SetPositionAndRotation(map.screen.p, Rot(map.screen)); var pc = pcGo.AddComponent<RoomComputer>(); pc.player = rig;
            var g = new Geo(); g.Card("Screen", Xf.Id, map.screenW, map.screenH, Geo.White, new Rect(0, 0, 1, 1), 9); foreach (MeshBuf b in g.bufs.Values) { b.light = new Color[b.v.Count]; pc.screen = Show("Screen", keep(ToMesh(b, "Screen", false)), mats["Screen"], pcGo.transform).GetComponent<Renderer>(); }
            pc.keys = new RoomComputer.KeySpot[map.keys.Count]; for (int i = 0; i < pc.keys.Length; i++) { KeyInfo k = map.keys[i]; pc.keys[i] = new RoomComputer.KeySpot { label = k.label, position = k.f.p, rotation = Rot(k.f), size = k.size }; }

            CosmeticShop shop = Shop(map, mats, keep, rig); Dressing(map, mats, keep, rig, shop); Culling(root, zones, rig);
            Radio(map, mats, keep, rig);
            EditorUtility.DisplayProgressBar(Title, "Sculpting the things in the basement...", .92f); Monsters(map, mats, rig);
            var power = new GameObject("Cinema Power").AddComponent<CinemaPower>(); power.player = rig; power.screens = films; power.photos = new Texture2D[6]; for (int i = 0; i < 6; i++) power.photos[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(PhotoPath(i + 1)); Xf mid = map.cinema.At(0, 5, 13); power.transform.position = mid.p; { var w = Object.FindAnyObjectByType<WorkerMonster>(); if (w != null) w.power = power; } power.booths = new Vector3[2]; for (int i = 0; i < 2; i++) power.booths[i] = map.cinema.Pt(new Vector3(i == 0 ? -12.4f : 12.4f, 3.6f, 30.1f));
            var tunes = new GameObject("Cinema Music").AddComponent<CinemaMusic>(); tunes.player = rig; tunes.power = power; tunes.lightsOn = Track("Cinema Lights On", false); tunes.lightsOff = Track("Cinema Lights Off", false); tunes.fromBelow = Track("Cinema From Below", false);
            new GameObject("Mall Ambience").AddComponent<MallAmbience>();

            EditorUtility.SetDirty(holder); EditorUtility.SetDirty(holder2); EditorUtility.SetDirty(holder3); AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene, ScenePath);
            // make the mall the first scene in the build, keeping the others after it
            var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) }; foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes) if (s.path != ScenePath) list.Add(s); EditorBuildSettings.scenes = list.ToArray();
            Selection.activeGameObject = rigGo; if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.LookAtDirect(new Vector3(3, 1.5f, 3), Quaternion.Euler(8, 225, 0), 6);
        }

        static MeshFilter Spot(string name, Xf f, Material mat, Transform parent) { GameObject go = Show(name, null, mat, parent); go.transform.SetPositionAndRotation(f.p, Rot(f)); return go.GetComponent<MeshFilter>(); }
        static MeshFilter OnHand(string name, Transform hand, Material mat) { GameObject go = Show(name, null, mat, hand); return go.GetComponent<MeshFilter>(); }

        static CosmeticShop Shop(MallMap map, Dictionary<string, Material> mats, System.Func<Mesh, Mesh> keep, GorillaRig rig)
        {
            var go = new GameObject("Cosmetics Shop"); go.transform.position = map.shopMiddle.p; var shop = go.AddComponent<CosmeticShop>(); shop.player = rig; Material m = mats["Glow"];
            var show = new GameObject("Items on display"); show.transform.SetParent(go.transform, false); shop.displays = show;
            MeshBuf[] looks = CosmeticModels.Buttons(MallMap.ButtonSize); shop.buttonLooks = new Mesh[looks.Length]; for (int i = 0; i < looks.Length; i++) shop.buttonLooks[i] = keep(ToMesh(looks[i], "Button " + i, false));
            shop.items = new Cosmetic[map.stock.Count]; shop.stations = new CosmeticShop.Station[map.stock.Count];
            for (int i = 0; i < map.stock.Count; i++)
            {
                MallMap.Item it = map.stock[i]; var c = new Cosmetic { id = it.id, name = it.name, slot = it.slot, price = it.price, mesh = keep(ToMesh(it.left, it.id, false)) }; if (it.right != null) c.rightMesh = keep(ToMesh(it.right, it.id + " right", false)); shop.items[i] = c;
                var spin = new GameObject(it.name).transform; spin.SetParent(show.transform, false); spin.SetPositionAndRotation(it.show.p, Rot(it.show)); GameObject model = Show("Model", c.mesh, mats["Cos"], spin); model.transform.localScale = Vector3.one * it.scale; model.transform.localPosition = it.middle * -it.scale;
                MeshFilter b = Spot(it.name + " button", it.button, m, show.transform); b.sharedMesh = shop.buttonLooks[1];
                shop.stations[i] = new CosmeticShop.Station { position = it.button.p, rotation = Rot(it.button), size = MallMap.ButtonSize, button = b, display = spin };
            }
            shop.playerLeft = OnHand("Worn item", rig.leftHand, mats["Cos"]); shop.playerRight = OnHand("Worn item", rig.rightHand, mats["Cos"]);

            var cg = new GameObject("Coin Counter"); cg.transform.SetParent(go.transform, false); cg.transform.SetPositionAndRotation(map.coinCounter.p, Rot(map.coinCounter)); var cc = cg.AddComponent<CoinCounter>();
            MeshBuf[] nums = CosmeticModels.Numerals(.036f); cc.spacing = .036f * 6; cc.numerals = new Mesh[10]; for (int i = 0; i < 10; i++) cc.numerals[i] = keep(ToMesh(nums[i], "Number " + i, false));
            cc.digits = new MeshFilter[7]; for (int i = 0; i < 7; i++) { GameObject d = Show("Digit", cc.numerals[0], m, cg.transform); d.SetActive(i == 0); cc.digits[i] = d.GetComponent<MeshFilter>(); }
            return shop;
        }

        /// <summary>Where each wardrobe button sits, in millimetres from the middle of the box.</summary>
        public static Rect KeyRect(int i) { if (i < 5) return new Rect(380, 322 - i * 118, 400, 100); if (i < 7) return new Rect(380 + (i - 5) * 205, -300, 195, 110); return new Rect(380, -440, 400, 110); }

        /// <summary>The gorilla head, able to open its mouth.</summary>
        static SkinnedMeshRenderer Face(Mesh m, Material mat, Transform parent)
        {
            Vector3[] v = m.vertices, by = new Vector3[v.Length]; for (int i = 0; i < v.Length; i++) by[i] = GorillaModel.Jaw(v[i], 1) - v[i]; m.AddBlendShapeFrame("Mouth open", 100, by, null, null);
            var go = new GameObject("Head"); go.transform.SetParent(parent, false); var r = go.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = m; r.sharedMaterial = mat; r.localBounds = new Bounds(Vector3.zero, Vector3.one * .6f); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return r;
        }

        /// <summary>The mirror and the touch screen in the dressing room.</summary>
        static void Dressing(MallMap map, Dictionary<string, Material> mats, System.Func<Mesh, Mesh> keep, GorillaRig rig, CosmeticShop shop)
        {
            Material cos = mats["Cos"]; const float light = .30f;
            var mg = new GameObject("Mirror"); mg.transform.SetPositionAndRotation(map.mirror.p, Rot(map.mirror)); var m = mg.AddComponent<MirrorGorilla>(); m.player = rig; m.shop = shop;
            m.body = new GameObject("Reflection").transform; m.body.SetParent(mg.transform, false); m.body.localScale = new Vector3(1, 1, -1);
            SkinnedMeshRenderer face = Face(ToMesh(GorillaModel.Head(light), "Gorilla head", false), cos, m.body); keep(face.sharedMesh); m.head = face.transform; var mouth = mg.AddComponent<MouthMover>(); mouth.face = face; mouth.listener = rig.head; m.torso = Show("Body", keep(ToMesh(GorillaModel.Torso(light), "Gorilla body", false)), cos, m.body).transform;
            Mesh up = keep(ToMesh(GorillaModel.Arm(false, light), "Gorilla upper arm", false)), low = keep(ToMesh(GorillaModel.Arm(true, light), "Gorilla lower arm", false)); m.upperArms = new Transform[2]; m.foreArms = new Transform[2]; m.hands = new Transform[2]; m.wornHands = new MeshFilter[2];
            for (int i = 0; i < 2; i++) { m.upperArms[i] = Show("Upper arm", up, cos, m.body).transform; m.foreArms[i] = Show("Lower arm", low, cos, m.body).transform; m.hands[i] = Show("Paw", keep(ToMesh(GorillaModel.Paw(i == 0, light), "Mirror paw " + i, false)), cos, m.body).transform; m.wornHands[i] = OnHand("Worn hands", m.hands[i], cos); }
            m.wornHead = OnHand("Worn head", m.head, cos); m.wornFace = OnHand("Worn face", m.head, cos); m.wornNeck = OnHand("Worn neck", m.torso, cos);

            var pg = new GameObject("Wardrobe Screen"); pg.transform.SetPositionAndRotation(map.panel.p, Rot(map.panel)); var w = pg.AddComponent<Wardrobe>(); w.player = rig; w.shop = shop;
            string[] word = { "ALL", "HEAD", "FACE", "NECK", "HANDS", "<", ">", "TAKE OFF" }; int[] id = { 0, 1, 2, 3, 4, 20, 21, 40 }; w.keys = new Wardrobe.Key[8]; for (int i = 0; i < 8; i++)
            {
                Rect r = KeyRect(i); Vector4 plain = i < 5 ? Geo.C(.62f, .62f, .60f) : i < 7 ? Geo.C(.34f, .36f, .38f) : Geo.C(.78f, .16f, .13f), ink = i < 5 ? Geo.C(.10f, .10f, .11f) : Geo.C(.95f, .94f, .90f); var k = w.keys[i] = new Wardrobe.Key { id = id[i], at = r.center, size = r.size }; k.plain = keep(ToMesh(CosmeticModels.PushButton(word[i], r.width * .001f, r.height * .001f, plain, ink), "Key " + i, false)); k.chosen = i < 5 ? keep(ToMesh(CosmeticModels.PushButton(word[i], r.width * .001f, r.height * .001f, Geo.C(.22f, .74f, .30f, .12f), Geo.C(.04f, .10f, .05f)), "Key " + i + " on", false)) : k.plain;
                k.cap = Show("Button " + word[i].Replace("<", "back").Replace(">", "next"), k.plain, mats["Glow"], pg.transform).GetComponent<MeshFilter>(); k.cap.transform.localPosition = new Vector3(r.center.x * .001f, r.center.y * .001f, 0);
            }
            w.screen = Show("Picture", null, mats["Touch"], pg.transform).GetComponent<MeshFilter>(); w.icons = new MeshFilter[Wardrobe.Cards]; for (int i = 0; i < w.icons.Length; i++) w.icons[i] = Show("Item " + (i + 1), null, cos, pg.transform).GetComponent<MeshFilter>();
            var ui = new SleekUi(); ui.Box(0, 0, 30, 30, 15, new Color(1, 1, 1, .9f), new Color(1, 1, 1, .9f), 0, 5); var dot = new Mesh { name = "Touch dot" }; ui.Send(dot); keep(dot);
            w.cursors = new Transform[2]; for (int i = 0; i < 2; i++) { w.cursors[i] = Show(i == 0 ? "Left touch" : "Right touch", dot, mats["Touch"], pg.transform).transform; w.cursors[i].GetComponent<Renderer>().sortingOrder = 1; w.cursors[i].gameObject.SetActive(false); }
        }

        const string Song = Root + "/Music/Lobby Radio.mp3";
        /// <summary>The lobby radio: loops the song and fades to nothing at the fountain, the same distance in every direction.</summary>
        static void Radio(MallMap map, Dictionary<string, Material> mats, System.Func<Mesh, Mesh> keep, GorillaRig rig)
        {
            var im = AssetImporter.GetAtPath(Song) as AudioImporter; if (im != null) { AudioImporterSampleSettings s = im.defaultSampleSettings; if (!im.forceToMono || s.loadType != AudioClipLoadType.Streaming) { im.forceToMono = true; s.loadType = AudioClipLoadType.Streaming; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = .7f; im.defaultSampleSettings = s; im.SaveAndReimport(); } }
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Song); if (clip == null) Debug.LogWarning("The radio has no song. Put one at " + Song + " and build the mall again.");
            var go = new GameObject("Lobby Radio"); go.transform.SetPositionAndRotation(map.radio.Pt(new Vector3(0, .13f, 0)), Rot(map.radio)); var a = go.AddComponent<AudioSource>(); a.clip = clip; a.loop = true; a.playOnAwake = true; a.volume = .8f; a.spatialBlend = 1; a.dopplerLevel = 0; a.spread = 70;
            Vector3 d = map.radio.p - map.fountain.p; d.y = 0; float reach = d.magnitude - MallMap.FountainEdge; a.minDistance = 1; a.maxDistance = reach; a.rolloffMode = AudioRolloffMode.Custom; a.SetCustomCurve(AudioSourceCurveType.CustomRolloff, new AnimationCurve(new Keyframe(0, 1, 0, 0), new Keyframe(.12f, .92f, -.9f, -.9f), new Keyframe(.5f, .36f, -1.0f, -1.0f), new Keyframe(1, 0, -.25f, 0)));
            var r = go.AddComponent<LobbyRadio>(); r.player = rig; r.speaker = a; r.green = keep(ToMesh(Props.RadioKnob(true), "Radio button on", false)); r.red = keep(ToMesh(Props.RadioKnob(false), "Radio button off", false)); r.button = Spot("Mute button", map.radioKnob, mats["Glow"], go.transform); r.button.sharedMesh = r.green;
        }

        /// <summary>A song from the Music folder, set up for streaming. mono for sounds that come from a place.</summary>
        static AudioClip Track(string name, bool mono)
        {
            string p = Root + "/Music/" + name + ".ogg"; var im = AssetImporter.GetAtPath(p) as AudioImporter; if (im == null) { Debug.LogWarning("Missing music: " + p); return null; } AudioImporterSampleSettings s = im.defaultSampleSettings; if (im.forceToMono != mono || s.loadType != AudioClipLoadType.Streaming) { im.forceToMono = mono; s.loadType = AudioClipLoadType.Streaming; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = .8f; im.defaultSampleSettings = s; im.SaveAndReimport(); } return AssetDatabase.LoadAssetAtPath<AudioClip>(p);
        }
        /// <summary>The two things that live underground: the crawler behind the screens, and the tall man in the lobby and hallways.</summary>
        static void Monsters(MallMap map, Dictionary<string, Material> mats, GorillaRig rig)
        {
            string store = Gen + "/MonsterMeshes.asset"; AssetDatabase.DeleteAsset(store); var holder = ScriptableObject.CreateInstance<MallMeshes>(); AssetDatabase.CreateAsset(holder, store); var voice = rig.gameObject.AddComponent<PlayerVoice>(); voice.head = rig.head;
            var q = new Mesh { name = "View card" }; q.vertices = new[] { new Vector3(-.1f, -.1f, 0), new Vector3(.1f, -.1f, 0), new Vector3(.1f, .1f, 0), new Vector3(-.1f, .1f, 0) }; q.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }; q.triangles = new[] { 0, 2, 1, 0, 3, 2 }; q.RecalculateBounds(); AssetDatabase.AddObjectToAsset(q, holder);

            NavMapAsset floor = Floor("UnderFloor", NavBuilder.Make(map)); var go = new GameObject("Crawler"); go.transform.position = floor.map.route[floor.map.route.Length / 4]; var c = go.AddComponent<CrawlerMonster>(); c.player = rig; c.voice = voice; c.ground = floor; c.bones = Bones(go.transform, CrawlSkeleton.Names, CrawlSkeleton.Rest, c.scale);
            c.closeUp = Rigged(MonsterModel.Make(1), "Crawler close up", mats, c.bones, CrawlSkeleton.Rest, CrawlSkeleton.Spine, go.transform, holder); c.farAway = Rigged(MonsterModel.Make(1.9f), "Crawler far away", mats, c.bones, CrawlSkeleton.Rest, CrawlSkeleton.Spine, go.transform, holder); c.screen = Card("Darkness and static", q, mats["Fear"], rig); c.music = Track("Crawler Chase", true);

            floor = Floor("LobbyFloor", NavBuilder.Tall(map)); go = new GameObject("Tall Man"); go.transform.position = floor.map.route[floor.map.route.Length / 4]; var m = go.AddComponent<TallManMonster>(); m.player = rig; m.voice = voice; m.ground = floor; m.bones = Bones(go.transform, RunSkeleton.Names, RunSkeleton.Rest, m.scale);
            m.closeUp = Rigged(TallManModel.Make(1), "Tall man close up", mats, m.bones, RunSkeleton.Rest, RunSkeleton.Spine, go.transform, holder); m.farAway = Rigged(TallManModel.Make(2), "Tall man far away", mats, m.bones, RunSkeleton.Rest, RunSkeleton.Spine, go.transform, holder); m.screen = Card("Blood", q, mats["Blood"], rig); m.music = Track("Tall Man Chase", true);

            // upstairs, behind the popcorn counter
            floor = Floor("CinemaFloor", NavBuilder.Upstairs(map)); go = new GameObject("Counter Worker"); var w = go.AddComponent<WorkerMonster>(); w.player = rig; w.voice = voice; w.ground = floor; w.home = map.popcorn.Pt(new Vector3(-.40f, 0, -1.20f)); w.homeYaw = Turn.Yaw(map.popcorn.z * -1f); go.transform.position = w.home; w.bones = Bones(go.transform, RunSkeleton.Names, RunSkeleton.Worker, w.scale);
            w.dressedNear = Rigged(WorkerModel.Make(1.2f, true), "Worker in uniform close up", mats, w.bones, RunSkeleton.Worker, RunSkeleton.Spine, go.transform, holder, "Lit"); w.dressedFar = Rigged(WorkerModel.Make(2.4f, true), "Worker in uniform far away", mats, w.bones, RunSkeleton.Worker, RunSkeleton.Spine, go.transform, holder, "Lit"); w.bareNear = Rigged(WorkerModel.Make(1.2f, false), "Worker close up", mats, w.bones, RunSkeleton.Worker, RunSkeleton.Spine, go.transform, holder, "Lit"); w.bareFar = Rigged(WorkerModel.Make(2.4f, false), "Worker far away", mats, w.bones, RunSkeleton.Worker, RunSkeleton.Spine, go.transform, holder, "Lit");
            var hat = new Geo(); WorkerModel.Cap(hat); foreach (MeshBuf b in hat.bufs.Values) { b.light = new Color[b.v.Count]; for (int i = 0; i < b.light.Length; i++) b.light[i] = new Color(.66f, .66f, .66f, 0); Mesh hm = ToMesh(b, "Worker cap", false); AssetDatabase.AddObjectToAsset(hm, holder); GameObject h = Show("Cap", hm, mats["Cos"], w.bones[RunSkeleton.Head]); h.transform.localPosition = RunSkeleton.Face - RunSkeleton.Worker[RunSkeleton.Head]; w.cap = h; }
            w.screen = c.screen; w.music = Track("Worker Chase", true); EditorUtility.SetDirty(holder);
        }
        static NavMapAsset Floor(string name, NavMap map) { string p = Gen + "/" + name + ".asset"; AssetDatabase.DeleteAsset(p); var a = ScriptableObject.CreateInstance<NavMapAsset>(); a.map = map; AssetDatabase.CreateAsset(a, p); EditorUtility.SetDirty(a); return a; }
        static Renderer Card(string name, Mesh q, Material mat, GorillaRig rig) { GameObject g = Show(name, q, mat, rig.head); g.layer = 2; g.transform.localPosition = new Vector3(0, 0, .5f); var r = g.GetComponent<Renderer>(); r.enabled = false; return r; }
        static Transform[] Bones(Transform parent, string[] names, Vector3[] rest, float scale) { var body = new GameObject("Bones").transform; body.SetParent(parent, false); body.localScale = Vector3.one * scale; var o = new Transform[rest.Length]; for (int i = 0; i < o.Length; i++) { var b = new GameObject(names[i]).transform; b.SetParent(body, false); b.localPosition = rest[i]; o[i] = b; } return o; }
        static SkinnedMeshRenderer Rigged(MonsterModel.Rigged r, string name, Dictionary<string, Material> mats, Transform[] bones, Vector3[] rest, int middle, Transform parent, Object holder, string look = "")
        {
            var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 }; int n = r.body.v.Count; var v = new List<Vector3>(r.body.v); v.AddRange(r.hair.v); var nn = new List<Vector3>(r.body.n); nn.AddRange(r.hair.n); var uv = new List<Vector2>(r.body.uv); uv.AddRange(r.hair.uv); var tint = new List<Vector4>(r.body.tint); tint.AddRange(r.hair.tint); var w = new List<BoneWeight>(r.bodyW); w.AddRange(r.hairW); m.SetVertices(v); m.SetNormals(nn); m.SetUVs(0, uv); m.SetUVs(1, tint); m.boneWeights = w.ToArray(); bool hairy = r.hair.v.Count > 0; m.subMeshCount = hairy ? 2 : 1; m.SetTriangles(r.body.t, 0); var h = new int[r.hair.t.Count]; for (int i = 0; i < h.Length; i++) h[i] = r.hair.t[i] + n; if (hairy) m.SetTriangles(h, 1);
            var bind = new Matrix4x4[bones.Length]; for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.Translate(-rest[i]); m.bindposes = bind; m.RecalculateBounds(); AssetDatabase.AddObjectToAsset(m, holder);
            var go = new GameObject(name); go.transform.SetParent(parent, false); var s = go.AddComponent<SkinnedMeshRenderer>(); s.sharedMesh = m; s.bones = bones; s.rootBone = bones[middle]; s.localBounds = new Bounds(Vector3.zero, Vector3.one * 3.2f); s.sharedMaterials = hairy ? new[] { mats["Monster" + look], mats["MonsterHair" + look] } : new[] { mats["Monster" + look] }; s.quality = SkinQuality.Bone4; s.shadowCastingMode = ShadowCastingMode.Off; s.receiveShadows = false; s.lightProbeUsage = LightProbeUsage.Off; s.reflectionProbeUsage = ReflectionProbeUsage.Off; return s;
        }

        /// <summary>Groups that get switched off when they cannot be seen.</summary>
        static void Culling(Transform root, Dictionary<string, Transform> zones, GorillaRig rig)
        {
            var list = new List<ZoneCuller.Zone>(); var inside = new Bounds(); foreach (KeyValuePair<string, Transform> k in zones)
            {
                var z = new ZoneCuller.Zone { name = k.Key, parts = k.Value.GetComponentsInChildren<Renderer>() }; if (z.parts.Length == 0) continue; z.area = z.parts[0].bounds; foreach (Renderer r in z.parts) z.area.Encapsulate(r.bounds);
                z.far = k.Key == "CinStairs" ? 30 : k.Key.EndsWith("Back") ? 32 : k.Key.StartsWith("Und") ? (k.Key == "UndLobby" ? 27 : k.Key.StartsWith("UndHall") ? 24 : 12) : k.Key.EndsWith("_D") ? 11 : k.Key.EndsWith("_F") ? 20 : k.Key == "Wardrobe" ? 14 : k.Key.StartsWith("Cin") ? (k.Key == "CinLobby" ? 27 : k.Key.StartsWith("CinHall") ? 24 : k.Key == "CinT3" || k.Key == "CinT6" ? 30 : 9) : k.Key == "Shop" ? 24 : 0; z.wing = k.Key.StartsWith("Wing") ? "NESW".IndexOf(k.Key[4]) : -1; if (z.far > 0 || z.wing >= 0) list.Add(z); if (k.Key == "Shop" || k.Key == "Wardrobe") { if (inside.size.sqrMagnitude < .01f) inside = z.area; else inside.Encapsulate(z.area); }
            }
            var c = root.gameObject.AddComponent<ZoneCuller>(); c.player = rig; c.zones = list.ToArray(); c.indoors = inside; var cin = new Bounds(); foreach (ZoneCuller.Zone z in list) if (z.name.StartsWith("Cin") && z.name != "CinStairs" && z.name != "CinBack") { if (cin.size.sqrMagnitude < .01f) cin = z.area; else cin.Encapsulate(z.area); } c.cinema = cin;
        }

        // ------------------------------------------------------------ testing menus
        [MenuItem("Roarilla/Testing/Give 1000 Coins", false, 50)]
        static void Give() { Wallet.Add(1000); Debug.Log("You now have " + Wallet.Coins + " coins."); }

        [MenuItem("Roarilla/Testing/Put Me Near The Counter Worker", false, 42)]
        static void MeetWorker() { var m = Object.FindAnyObjectByType<WorkerMonster>(); if (m == null || !EditorApplication.isPlaying) Debug.LogWarning("Press Play first, then use this to go to the counter worker."); else { m.BringPlayer(); Debug.Log("He is behind the popcorn counter. Use Roarilla > Testing > Cinema Blackout Now to see what he does in the dark. F turns on your headlamp."); } }

        [MenuItem("Roarilla/Testing/Put Me Near The Tall Man", false, 41)]
        static void MeetHim() { var m = Object.FindAnyObjectByType<TallManMonster>(); if (m == null || !EditorApplication.isPlaying) Debug.LogWarning("Press Play first, then use this to go to the tall man."); else { m.BringPlayer(); Debug.Log("He is close. Talk into your microphone, or hold V to talk and B to shout. F turns on your headlamp."); } }

        [MenuItem("Roarilla/Testing/Put Me Near The Crawler", false, 40)]
        static void Meet() { var m = Object.FindAnyObjectByType<CrawlerMonster>(); if (m == null || !EditorApplication.isPlaying) Debug.LogWarning("Press Play first, then use this to go to the monster."); else { m.BringPlayer(); Debug.Log("She is close. Talk into your microphone, or hold V to talk and B to shout. F turns on your headlamp."); } }

        [MenuItem("Roarilla/Testing/Cinema Blackout Now", false, 60)]
        static void Blackout() { var p = Object.FindAnyObjectByType<CinemaPower>(); if (p == null || !EditorApplication.isPlaying) Debug.LogWarning("Press Play first, then use this to turn the cinema lights off."); else p.BlackoutNow(); }

        [MenuItem("Roarilla/Testing/Cinema Screens Flicker Now", false, 61)]
        static void Films() { var p = Object.FindAnyObjectByType<CinemaPower>(); if (p == null || !EditorApplication.isPlaying) Debug.LogWarning("Press Play first, then use this to make the screens flicker."); else p.FlickerNow(); }

        [MenuItem("Roarilla/Testing/Reset Coins And Cosmetics", false, 51)]
        static void ResetAll()
        {
            if (!EditorUtility.DisplayDialog("Reset coins and cosmetics", "This sets your coins back to 0 and removes every cosmetic you bought on this PC.", "Reset", "Cancel")) return;
            CosmeticShop shop = Object.FindAnyObjectByType<CosmeticShop>(); if (shop != null) foreach (Cosmetic c in shop.items) Locker.Forget(c); else Debug.LogWarning("Open the mall scene to reset cosmetics too.");
            PlayerPrefs.DeleteKey("Roarilla.Started"); Wallet.Clear();
        }

        static void Dust(Transform root, Material mat)
        {
            var go = new GameObject("Dust in the moonlight"); go.transform.SetParent(root, false); go.transform.position = new Vector3(2, 4.5f, 2); var ps = go.AddComponent<ParticleSystem>();
            var m = ps.main; m.loop = true; m.prewarm = true; m.startLifetime = 14; m.startSpeed = .03f; m.startSize = new ParticleSystem.MinMaxCurve(.012f, .035f); m.startColor = new Color(.7f, .82f, 1f, .75f); m.maxParticles = 160; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var e = ps.emission; e.rateOverTime = 11; var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(12, 8, 12);
            var n = ps.noise; n.enabled = true; n.strength = .06f; n.frequency = .3f;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
