using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using StaticBloom.Core;
using StaticBloom.Data;
using StaticBloom.Machines;
using StaticBloom.Player;
using StaticBloom.UI;
using StaticBloom.World;

namespace StaticBloom.Editor
{
    public static class StaticBloomProjectBuilder
    {
        private const string SO_DIR = "Assets/ScriptableObjects";
        private const string PREFAB_DIR = "Assets/Prefabs";
        private const string SCENE_DIR = "Assets/Scenes";
        private const string MAT_DIR = "Assets/Materials";

        [MenuItem("StaticBloom/Rebuild Entire Project")]
        public static void BuildAll()
        {
            EnsureFolders();
            SetupLayers();
            ConfigureSpritesAndAudio();

            Font latoFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Lato-Regular.ttf");
            if (latoFont == null) latoFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            Material spriteLitMat = CreateSpriteLitMaterial();
            Material lineMat = CreateAdditiveLineMaterial();
            VolumeProfile postProfile = CreatePostProcessProfile();

            PlayerConfig playerConfig = CreatePlayerConfig();
            GameObject projectilePrefab = CreateProjectilePrefab(lineMat);

            var machineDataMap = new Dictionary<MachineType, MachineData>
            {
                [MachineType.SentryTurret] = CreateMachineData("Machine_SentryTurret", MachineType.SentryTurret, "Sentry Turret", 75, 9.0f, 8.0f, 1.25f, 15, 11.5f, 0f, 22f, 30f, 0.55f, 15f),
                [MachineType.HeavyTurret] = CreateMachineData("Machine_HeavyTurret", MachineType.HeavyTurret, "Heavy Suppressor", 135, 9.8f, 8.8f, 1.85f, 18, 12.5f, 0f, 32f, 30f, 0.72f, 22f),
                [MachineType.PatrolDrone] = CreateMachineData("Machine_PatrolDrone", MachineType.PatrolDrone, "Patrol Drone", 60, 8.8f, 7.2f, 1.45f, 12, 11.0f, 3.0f, 20f, 30f, 0.50f, 14f),
                [MachineType.SecurityDoor] = CreateMachineData("Machine_SecurityDoor", MachineType.SecurityDoor, "Security Bulkhead", 9999, 0f, 0f, 0f, 0, 0f, 0f, 15f, 30f, 0.45f, 10f)
            };

            machineDataMap[MachineType.SentryTurret].prefab = CreateTurretPrefab("SentryTurret", false, spriteLitMat, lineMat);
            machineDataMap[MachineType.HeavyTurret].prefab = CreateTurretPrefab("HeavyTurret", true, spriteLitMat, lineMat);
            machineDataMap[MachineType.PatrolDrone].prefab = CreateDronePrefab(spriteLitMat, lineMat);
            machineDataMap[MachineType.SecurityDoor].prefab = CreateDoorPrefab(spriteLitMat);

            foreach (var kv in machineDataMap) EditorUtility.SetDirty(kv.Value);

            GameObject playerPrefab = CreatePlayerPrefab(playerConfig, spriteLitMat, lineMat);
            GameObject batteryPrefab = CreateBatteryPickupPrefab(spriteLitMat);
            GameObject logPrefab = CreateDataLogPickupPrefab(spriteLitMat);
            GameObject exitPrefab = CreateExitTriggerPrefab(spriteLitMat);
            GameObject reactorPrefab = CreateReactorCorePrefab(spriteLitMat);
            GameObject wallPrefab = CreateWallPrefab("WallBlock", "Assets/Sprites/wall_tile.png", spriteLitMat);
            GameObject pillarPrefab = CreateWallPrefab("CoverPillar", "Assets/Sprites/pillar_cover.png", spriteLitMat);

            List<RoomData> rooms = CreateAllRoomData();
            RoomCatalog catalog = CreateRoomCatalog(rooms);

            GameObject audioManagerPrefab = CreateAudioManagerPrefab();
            GameObject gameManagerPrefab = CreateGameManagerPrefab(catalog);

            var buildScenes = new List<EditorBuildSettingsScene>();
            string mainMenuPath = BuildMainMenuScene(latoFont, postProfile, gameManagerPrefab, audioManagerPrefab, spriteLitMat);
            buildScenes.Add(new EditorBuildSettingsScene(mainMenuPath, true));

            foreach (var room in rooms)
            {
                string scenePath = BuildRoomScene(
                    room, catalog, machineDataMap, projectilePrefab,
                    playerPrefab, batteryPrefab, logPrefab, exitPrefab, reactorPrefab,
                    wallPrefab, pillarPrefab, gameManagerPrefab, audioManagerPrefab,
                    latoFont, postProfile, spriteLitMat);
                buildScenes.Add(new EditorBuildSettingsScene(scenePath, true));
            }

            EditorBuildSettings.scenes = buildScenes.ToArray();
            PlayerSettings.productName = "Static Bloom";
            PlayerSettings.companyName = "EC-334 Team";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("StaticBloomProjectBuilder: Full project build complete! Scenes registered: " + buildScenes.Count);
        }

        [MenuItem("StaticBloom/Build Windows Standalone")]
        public static void BuildWindowsStandalone()
        {
            BuildAll();
            string buildPath = "Builds/StaticBloom.exe";
            Directory.CreateDirectory("Builds");
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
                locationPathName = buildPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"StaticBloom Standalone Build Result: {report.summary.result} | Errors: {report.summary.totalErrors} | Size: {report.summary.totalSize} bytes");
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                throw new System.Exception("Windows standalone build failed with errors: " + report.summary.totalErrors);
            }
        }

        private static void EnsureFolders()
        {
            string[] dirs = { SO_DIR, PREFAB_DIR, SCENE_DIR, MAT_DIR };
            foreach (string d in dirs)
            {
                if (!AssetDatabase.IsValidFolder(d))
                {
                    string parent = Path.GetDirectoryName(d).Replace('\\', '/');
                    string child = Path.GetFileName(d);
                    AssetDatabase.CreateFolder(parent, child);
                }
            }
        }

        private static void SetupLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            SetLayer(layers, 8, "Wall");
            SetLayer(layers, 9, "Machine");
            SetLayer(layers, 10, "Player");
            SetLayer(layers, 11, "Projectile");
            tagManager.ApplyModifiedProperties();
        }

        private static void SetLayer(SerializedProperty layers, int index, string name)
        {
            SerializedProperty sp = layers.GetArrayElementAtIndex(index);
            if (sp != null) sp.stringValue = name;
        }

        private static void ConfigureSpritesAndAudio()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Sprites" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;

                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 128f;
                ti.filterMode = FilterMode.Bilinear;
                ti.textureCompression = TextureImporterCompression.Uncompressed;

                if (path.EndsWith("floor_tile.png"))
                {
                    ti.wrapMode = TextureWrapMode.Repeat;
                    TextureImporterSettings tis = new TextureImporterSettings();
                    ti.ReadTextureSettings(tis);
                    tis.spriteMeshType = SpriteMeshType.FullRect;
                    ti.SetTextureSettings(tis);
                }
                else if (path.EndsWith("ui_panel_9slice.png") || path.EndsWith("ui_button_9slice.png"))
                {
                    ti.spriteBorder = new Vector4(24, 24, 24, 24);
                }
                ti.SaveAndReimport();
            }

            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AudioImporter ai = AssetImporter.GetAtPath(path) as AudioImporter;
                if (ai == null) continue;

                AudioImporterSampleSettings ss = ai.defaultSampleSettings;
                if (Path.GetFileName(path).StartsWith("music_"))
                {
                    ss.loadType = AudioClipLoadType.Streaming;
                    ss.compressionFormat = AudioCompressionFormat.Vorbis;
                }
                else
                {
                    ss.loadType = AudioClipLoadType.DecompressOnLoad;
                    ss.compressionFormat = AudioCompressionFormat.PCM;
                }
                ai.defaultSampleSettings = ss;
                ai.SaveAndReimport();
            }
        }

        private static Material CreateSpriteLitMaterial()
        {
            string path = $"{MAT_DIR}/SpriteLit2D.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = sh;
            }
            return mat;
        }

        private static Material CreateAdditiveLineMaterial()
        {
            string path = $"{MAT_DIR}/AdditiveBeam.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Sprites/Default");
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        private static VolumeProfile CreatePostProcessProfile()
        {
            string path = $"{MAT_DIR}/StaticBloomPostProfile.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            if (!profile.TryGet(out Bloom bloom)) bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.65f);
            bloom.scatter.Override(0.55f);

            if (!profile.TryGet(out Vignette vig)) vig = profile.Add<Vignette>(true);
            vig.active = true;
            vig.intensity.Override(0.24f);
            vig.smoothness.Override(0.42f);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static Sprite LoadSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/{fileName}");
        }

        private static PlayerConfig CreatePlayerConfig()
        {
            string path = $"{SO_DIR}/PlayerConfig.asset";
            var cfg = AssetDatabase.LoadAssetAtPath<PlayerConfig>(path);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<PlayerConfig>();
                AssetDatabase.CreateAsset(cfg, path);
            }
            cfg.moveSpeed = 6.2f;
            cfg.acceleration = 50f;
            cfg.hackSlowMultiplier = 0.58f;
            cfg.maxHealth = 100;
            cfg.invulnerabilityDuration = 0.45f;
            cfg.maxBattery = 100f;
            cfg.startingBattery = 100f;
            cfg.batteryPerCell = 35f;
            cfg.passiveBatteryRegen = 2.0f;
            cfg.maxInfection = 100f;
            cfg.passiveInfectionDecay = 1.25f;
            cfg.dangerThreshold = 70f;
            cfg.hackRange = 5.8f;
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static MachineData CreateMachineData(string assetName, MachineType type, string display, int hp,
            float detect, float attack, float fireRate, int dmg, float projSpd, float moveSpd,
            float hackCost, float hackDur, float channelTime, float infGain)
        {
            string path = $"{SO_DIR}/{assetName}.asset";
            var md = AssetDatabase.LoadAssetAtPath<MachineData>(path);
            if (md == null)
            {
                md = ScriptableObject.CreateInstance<MachineData>();
                AssetDatabase.CreateAsset(md, path);
            }
            md.machineType = type;
            md.displayName = display;
            md.maxHealth = hp;
            md.detectionRange = detect;
            md.attackRange = attack;
            md.fireRate = fireRate;
            md.damage = dmg;
            md.projectileSpeed = projSpd;
            md.moveSpeed = moveSpd;
            md.memoryDuration = 2.0f;
            md.canBeHacked = true;
            md.hackCost = hackCost;
            md.hackDuration = hackDur;
            md.hackChannelTime = channelTime;
            md.infectionGain = infGain;
            EditorUtility.SetDirty(md);
            return md;
        }

        private static ParticleSystem AddBurstParticleSystem(GameObject parent, string name, Color color, int maxParticles, float lifetime, float speed, float size, Sprite sprite)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.6f;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = color;
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.25f;

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            colOverLife.color = grad;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.material = CreateAdditiveLineMaterial();
            psr.sortingOrder = 25;
            return ps;
        }

        private static Light2D AddPointLight(GameObject parent, string name, Color color, float intensity, float outerRadius)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.pointLightInnerRadius = outerRadius * 0.2f;
            l.pointLightOuterRadius = outerRadius;
            l.falloffIntensity = 0.55f;
            return l;
        }

        private static GameObject CreateProjectilePrefab(Material lineMat)
        {
            GameObject root = new GameObject("Projectile");
            root.layer = 11;
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite("projectile_orb.png");
            sr.sortingOrder = 16;

            var tr = root.AddComponent<TrailRenderer>();
            tr.time = 0.14f;
            tr.startWidth = 0.16f;
            tr.endWidth = 0.02f;
            tr.material = lineMat;
            tr.sortingOrder = 15;
            tr.startColor = new Color(1f, 1f, 1f, 0.65f);
            tr.endColor = new Color(1f, 1f, 1f, 0f);

            var col = root.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.16f;

            var rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.isKinematic = true;

            var proj = root.AddComponent<Projectile>();
            proj.spriteRenderer = sr;

            AddPointLight(root, "Glow", Color.white, 0.75f, 1.5f);

            string path = $"{PREFAB_DIR}/Projectile.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreatePlayerPrefab(PlayerConfig config, Material litMat, Material lineMat)
        {
            GameObject root = new GameObject("Player");
            root.layer = 10;
            root.tag = "Player";

            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite("player_engineer.png");
            sr.material = litMat;
            sr.sortingOrder = 12;
            root.transform.localScale = new Vector3(0.78f, 0.78f, 1f);

            var rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var col = root.AddComponent<CircleCollider2D>();
            col.radius = 0.48f;

            var movement = root.AddComponent<PlayerMovement>();
            var health = root.AddComponent<Health>();
            var battery = root.AddComponent<BatteryController>();
            var infection = root.AddComponent<InfectionController>();
            var targeter = root.AddComponent<HackTargeter>();
            var device = root.AddComponent<HackingDevice>();
            var input = root.AddComponent<InputReader>();
            var pc = root.AddComponent<PlayerController>();

            GameObject emitterTip = new GameObject("EmitterTip");
            emitterTip.transform.SetParent(root.transform, false);
            emitterTip.transform.localPosition = new Vector3(0.75f, 0.05f, 0f);

            GameObject ringGo = new GameObject("HackRangeRing");
            ringGo.transform.SetParent(root.transform, false);
            var ringSr = ringGo.AddComponent<SpriteRenderer>();
            ringSr.sprite = LoadSprite("range_ring.png");
            ringSr.color = new Color(1.0f, 0.72f, 0.05f, 0.24f);
            ringSr.sortingOrder = 3;

            GameObject retGo = new GameObject("TargetReticle");
            retGo.transform.SetParent(root.transform, false);
            var retSr = retGo.AddComponent<SpriteRenderer>();
            retSr.sprite = LoadSprite("reticle_ring.png");
            retSr.color = new Color(1.0f, 0.72f, 0.05f, 0.90f);
            retSr.sortingOrder = 22;
            retGo.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
            retGo.SetActive(false);

            GameObject beamGo = new GameObject("HackBeam");
            beamGo.transform.SetParent(root.transform, false);
            var lr = beamGo.AddComponent<LineRenderer>();
            lr.material = lineMat;
            lr.startWidth = 0.09f;
            lr.endWidth = 0.05f;
            lr.startColor = new Color(1.0f, 0.78f, 0.15f, 0.96f);
            lr.endColor = new Color(0.02f, 0.96f, 0.61f, 0.96f);
            lr.sortingOrder = 20;
            lr.enabled = false;

            AddPointLight(root, "SuitLight", new Color(1.0f, 0.84f, 0.48f), 1.22f, 7.8f);
            var hackBurst = AddBurstParticleSystem(root, "HackBurst", new Color(0.02f, 0.96f, 0.61f, 1f), 32, 0.45f, 3.8f, 0.16f, LoadSprite("particle_spark.png"));
            var hitBurst = AddBurstParticleSystem(root, "HitBurst", new Color(1.0f, 0.16f, 0.43f, 1f), 24, 0.35f, 3.2f, 0.14f, LoadSprite("particle_spark.png"));

            targeter.rangeRingRenderer = ringSr;
            targeter.targetReticle = retGo.transform;
            targeter.reticleRenderer = retSr;

            device.emitterTip = emitterTip.transform;
            device.beamLine = lr;
            device.hackBurstParticles = hackBurst;

            pc.config = config;
            pc.wallLayerMask = LayerMask.GetMask("Wall");
            pc.Movement = movement;
            pc.Health = health;
            pc.Battery = battery;
            pc.Infection = infection;
            pc.Targeter = targeter;
            pc.HackingDevice = device;
            pc.InputReader = input;
            pc.hitBurstParticles = hitBurst;
            pc.bodySprite = sr;

            string path = $"{PREFAB_DIR}/Player.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateTurretPrefab(string name, bool heavy, Material litMat, Material lineMat)
        {
            GameObject root = new GameObject(name);
            root.layer = 9;
            root.transform.localScale = heavy ? new Vector3(0.92f, 0.92f, 1f) : new Vector3(0.82f, 0.82f, 1f);

            var col = root.AddComponent<CircleCollider2D>();
            col.radius = 0.65f;

            var baseSr = root.AddComponent<SpriteRenderer>();
            baseSr.sprite = LoadSprite("turret_base.png");
            baseSr.material = litMat;
            baseSr.sortingOrder = 8;

            GameObject headGo = new GameObject("Head");
            headGo.transform.SetParent(root.transform, false);
            var headSr = headGo.AddComponent<SpriteRenderer>();
            headSr.sprite = LoadSprite(heavy ? "heavy_turret_head.png" : "turret_head.png");
            headSr.material = litMat;
            headSr.sortingOrder = 10;

            GameObject lensGo = new GameObject("Lens");
            lensGo.transform.SetParent(headGo.transform, false);
            var lensSr = lensGo.AddComponent<SpriteRenderer>();
            lensSr.sprite = LoadSprite(heavy ? "heavy_turret_lens.png" : "turret_lens.png");
            lensSr.sortingOrder = 11;

            GameObject sporeGo = new GameObject("SporeOverlay");
            sporeGo.transform.SetParent(headGo.transform, false);
            var sporeSr = sporeGo.AddComponent<SpriteRenderer>();
            sporeSr.sprite = LoadSprite("turret_spore_overlay.png");
            sporeSr.sortingOrder = 12;

            GameObject muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(headGo.transform, false);
            muzzle.transform.localPosition = new Vector3(0.85f, 0f, 0f);

            GameObject ringGo = new GameObject("AllyRing");
            ringGo.transform.SetParent(root.transform, false);
            var ringSr = ringGo.AddComponent<SpriteRenderer>();
            ringSr.sprite = LoadSprite("circle_ring.png");
            ringSr.sortingOrder = 4;
            ringSr.enabled = false;

            GameObject laserGo = new GameObject("LaserSight");
            laserGo.transform.SetParent(root.transform, false);
            var lr = laserGo.AddComponent<LineRenderer>();
            lr.material = lineMat;
            lr.startWidth = 0.04f;
            lr.endWidth = 0.02f;
            lr.positionCount = 2;
            lr.sortingOrder = 7;
            lr.enabled = false;

            var light = AddPointLight(root, "StatusLight", new Color(0.95f, 0.24f, 0.32f), 1.2f, 4.2f);
            var destroyPs = AddBurstParticleSystem(root, "DestroyBurst", new Color(0.95f, 0.45f, 0.25f, 1f), 32, 0.55f, 4.5f, 0.2f, LoadSprite("particle_spark.png"));

            var mc = root.AddComponent<MachineController>();
            mc.Health = root.AddComponent<Health>();
            mc.Targeting = root.AddComponent<Targeting>();
            mc.Weapon = root.AddComponent<WeaponController>();
            mc.Hackable = root.AddComponent<Hackable>();

            mc.Weapon.rotatingHead = headGo.transform;
            mc.Weapon.muzzlePoint = muzzle.transform;
            mc.Weapon.laserSight = lr;

            mc.chassisRenderer = baseSr;
            mc.headRenderer = headSr;
            mc.lensRenderer = lensSr;
            mc.sporeOverlayRenderer = sporeSr;
            mc.allyRingRenderer = ringSr;
            mc.statusLight = light;
            mc.destroyParticles = destroyPs;

            string path = $"{PREFAB_DIR}/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateDronePrefab(Material litMat, Material lineMat)
        {
            GameObject root = new GameObject("PatrolDrone");
            root.layer = 9;
            root.transform.localScale = new Vector3(0.76f, 0.76f, 1f);

            var rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            var col = root.AddComponent<CircleCollider2D>();
            col.radius = 0.52f;

            var chassisSr = root.AddComponent<SpriteRenderer>();
            chassisSr.sprite = LoadSprite("drone_chassis.png");
            chassisSr.material = litMat;
            chassisSr.sortingOrder = 11;

            GameObject lightsGo = new GameObject("Lights");
            lightsGo.transform.SetParent(root.transform, false);
            var lightsSr = lightsGo.AddComponent<SpriteRenderer>();
            lightsSr.sprite = LoadSprite("drone_lights.png");
            lightsSr.sortingOrder = 12;

            GameObject sporeGo = new GameObject("SporeOverlay");
            sporeGo.transform.SetParent(root.transform, false);
            var sporeSr = sporeGo.AddComponent<SpriteRenderer>();
            sporeSr.sprite = LoadSprite("drone_spore_overlay.png");
            sporeSr.sortingOrder = 13;

            GameObject muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(root.transform, false);
            muzzle.transform.localPosition = new Vector3(0.68f, 0f, 0f);

            GameObject ringGo = new GameObject("AllyRing");
            ringGo.transform.SetParent(root.transform, false);
            var ringSr = ringGo.AddComponent<SpriteRenderer>();
            ringSr.sprite = LoadSprite("circle_ring.png");
            ringSr.sortingOrder = 4;
            ringSr.enabled = false;

            GameObject laserGo = new GameObject("LaserSight");
            laserGo.transform.SetParent(root.transform, false);
            var lr = laserGo.AddComponent<LineRenderer>();
            lr.material = lineMat;
            lr.startWidth = 0.035f;
            lr.endWidth = 0.015f;
            lr.positionCount = 2;
            lr.sortingOrder = 7;
            lr.enabled = false;

            var light = AddPointLight(root, "StatusLight", new Color(0.95f, 0.24f, 0.32f), 1.15f, 4.0f);
            var destroyPs = AddBurstParticleSystem(root, "DestroyBurst", new Color(0.95f, 0.45f, 0.25f, 1f), 28, 0.5f, 4.2f, 0.18f, LoadSprite("particle_spark.png"));

            var mc = root.AddComponent<MachineController>();
            mc.Health = root.AddComponent<Health>();
            mc.Targeting = root.AddComponent<Targeting>();
            mc.Weapon = root.AddComponent<WeaponController>();
            mc.DroneMotor = root.AddComponent<DroneMotor>();
            mc.Hackable = root.AddComponent<Hackable>();

            mc.Weapon.rotatingHead = root.transform;
            mc.Weapon.muzzlePoint = muzzle.transform;
            mc.Weapon.laserSight = lr;

            mc.chassisRenderer = chassisSr;
            mc.lensRenderer = lightsSr;
            mc.sporeOverlayRenderer = sporeSr;
            mc.allyRingRenderer = ringSr;
            mc.statusLight = light;
            mc.destroyParticles = destroyPs;

            string path = $"{PREFAB_DIR}/PatrolDrone.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateDoorPrefab(Material litMat)
        {
            GameObject root = new GameObject("SecurityDoor");
            root.layer = 9;

            var trigCol = root.AddComponent<BoxCollider2D>();
            trigCol.isTrigger = true;
            trigCol.size = new Vector2(2.2f, 1.1f);

            var frameSr = root.AddComponent<SpriteRenderer>();
            frameSr.sprite = LoadSprite("door_frame.png");
            frameSr.material = litMat;
            frameSr.sortingOrder = 7;

            GameObject leafGo = new GameObject("DoorLeaf");
            leafGo.transform.SetParent(root.transform, false);
            leafGo.layer = 8; // Wall layer when closed!
            var leafSr = leafGo.AddComponent<SpriteRenderer>();
            leafSr.sprite = LoadSprite("door_leaf.png");
            leafSr.material = litMat;
            leafSr.sortingOrder = 8;

            var blockCol = leafGo.AddComponent<BoxCollider2D>();
            blockCol.size = new Vector2(1.85f, 0.72f);

            GameObject lightStrip = new GameObject("DoorLight");
            lightStrip.transform.SetParent(leafGo.transform, false);
            var stripSr = lightStrip.AddComponent<SpriteRenderer>();
            stripSr.sprite = LoadSprite("door_light.png");
            stripSr.sortingOrder = 9;

            GameObject ringGo = new GameObject("AllyRing");
            ringGo.transform.SetParent(root.transform, false);
            var ringSr = ringGo.AddComponent<SpriteRenderer>();
            ringSr.sprite = LoadSprite("circle_ring.png");
            ringSr.sortingOrder = 4;
            ringSr.enabled = false;

            var light = AddPointLight(root, "StatusLight", new Color(0.92f, 0.24f, 0.30f), 1.0f, 3.2f);

            var mc = root.AddComponent<MachineController>();
            mc.Door = root.AddComponent<DoorController>();
            mc.Hackable = root.AddComponent<Hackable>();

            mc.Door.doorLeaf = leafGo.transform;
            mc.Door.blockingCollider = blockCol;
            mc.Door.statusLight = stripSr;
            mc.Door.openLocalPos = new Vector3(1.85f, 0f, 0f);

            mc.chassisRenderer = leafSr;
            mc.lensRenderer = stripSr;
            mc.allyRingRenderer = ringSr;
            mc.statusLight = light;

            string path = $"{PREFAB_DIR}/SecurityDoor.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateBatteryPickupPrefab(Material litMat)
        {
            GameObject root = new GameObject("BatteryPickup");
            root.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite("battery_cell.png");
            sr.material = litMat;
            sr.sortingOrder = 6;
            var col = root.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.55f;
            var bp = root.AddComponent<BatteryPickup>();
            bp.burstParticles = AddBurstParticleSystem(root, "Burst", new Color(0.95f, 0.64f, 0.38f, 1f), 18, 0.4f, 3.0f, 0.14f, LoadSprite("particle_spark.png"));
            AddPointLight(root, "Glow", new Color(0.95f, 0.64f, 0.38f), 0.9f, 2.5f);

            string path = $"{PREFAB_DIR}/BatteryPickup.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateDataLogPickupPrefab(Material litMat)
        {
            GameObject root = new GameObject("DataLogPickup");
            root.transform.localScale = new Vector3(0.78f, 0.78f, 1f);
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite("data_log.png");
            sr.material = litMat;
            sr.sortingOrder = 6;
            var col = root.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.58f;
            root.AddComponent<DataLogPickup>();
            AddPointLight(root, "Glow", new Color(0.36f, 0.75f, 0.92f), 0.95f, 2.6f);

            string path = $"{PREFAB_DIR}/DataLogPickup.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateExitTriggerPrefab(Material litMat)
        {
            GameObject root = new GameObject("ExitTrigger");
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite("exit_pad.png");
            sr.material = litMat;
            sr.sortingOrder = 2;

            var col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.6f, 1.6f);

            var et = root.AddComponent<ExitTrigger>();
            et.padLightRenderer = sr;
            et.beaconLight = AddPointLight(root, "Beacon", new Color(0.18f, 0.92f, 0.65f), 1.4f, 4.2f);

            string path = $"{PREFAB_DIR}/ExitTrigger.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateReactorCorePrefab(Material litMat)
        {
            GameObject root = new GameObject("ReactorCore");
            root.layer = 8; // solid cover in center
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite("reactor_core.png");
            sr.material = litMat;
            sr.sortingOrder = 7;

            var solidCol = root.AddComponent<CircleCollider2D>();
            solidCol.radius = 1.6f;

            GameObject trigGo = new GameObject("InteractZone");
            trigGo.transform.SetParent(root.transform, false);
            var trigCol = trigGo.AddComponent<CircleCollider2D>();
            trigCol.isTrigger = true;
            trigCol.radius = 2.6f;

            GameObject glowGo = new GameObject("CoreGlow");
            glowGo.transform.SetParent(root.transform, false);
            var glowSr = glowGo.AddComponent<SpriteRenderer>();
            glowSr.sprite = LoadSprite("circle_solid.png");
            glowSr.sortingOrder = 8;
            glowGo.transform.localScale = new Vector3(1.1f, 1.1f, 1f);

            var rc = root.AddComponent<ReactorCore>();
            rc.coreGlowRenderer = glowSr;
            rc.coreLight = AddPointLight(root, "ReactorLight", new Color(0.95f, 0.35f, 0.25f), 1.8f, 7.0f);
            rc.reactorParticles = AddBurstParticleSystem(root, "ReactorBurst", new Color(0.22f, 0.92f, 0.78f, 1f), 40, 0.8f, 5.5f, 0.22f, LoadSprite("particle_spark.png"));

            string path = $"{PREFAB_DIR}/ReactorCore.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateWallPrefab(string name, string spritePath, Material litMat)
        {
            GameObject root = new GameObject(name);
            root.layer = 8;
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.material = litMat;
            sr.sortingOrder = 5;

            var col = root.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2f, 2f);

            string path = $"{PREFAB_DIR}/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateAudioManagerPrefab()
        {
            GameObject root = new GameObject("AudioManager");
            var am = root.AddComponent<AudioManager>();
            am.ambientMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/music_ambient.wav");
            am.intenseMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/music_intense.wav");
            am.uiHoverClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_ui_hover.wav");
            am.uiClickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_ui_click.wav");
            am.hackStartClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_hack_start.wav");
            am.hackLoopClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_hack_loop.wav");
            am.hackSuccessClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_hack_success.wav");
            am.hackFailClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_hack_fail.wav");
            am.machineWakeClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_machine_wake.wav");
            am.machineRevertClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_machine_revert.wav");
            am.turretShootClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_turret_shoot.wav");
            am.droneShootClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_drone_shoot.wav");
            am.hitPlayerClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_hit_player.wav");
            am.hitMachineClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_hit_machine.wav");
            am.machineDestroyClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_machine_destroy.wav");
            am.doorOpenClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_door_open.wav");
            am.doorCloseClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_door_close.wav");
            am.pickupBatteryClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_pickup_battery.wav");
            am.pickupLogClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_pickup_log.wav");
            am.reactorStartClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_reactor_start.wav");
            am.victoryClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_victory.wav");
            am.gameoverClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_gameover.wav");
            am.dashClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_dash.wav");

            string path = $"{PREFAB_DIR}/AudioManager.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateGameManagerPrefab(RoomCatalog catalog)
        {
            GameObject root = new GameObject("GameManager");
            var gm = root.AddComponent<GameManager>();
            gm.roomCatalog = catalog;

            string path = $"{PREFAB_DIR}/GameManager.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static List<RoomData> CreateAllRoomData()
        {
            var list = new List<RoomData>();

            // SECTION 01: AIRLOCK RECEIVING
            var r1 = CreateOrLoadRoom("Room_01", 0, "SEC-01", "Airlock Receiving", "LOW THREAT",
                "AIM AT THE TURRET AND HOLD [LMB] OR [SPACE] TO HACK IT", 75f,
                new Vector2(26f, 16f), new Vector2(-10.5f, 0f), new Vector2(10.5f, 0f), false, Vector2.zero);
            r1.walls.Add(new WallBlockEntry { position = new Vector2(-4f, 3.5f), size = new Vector2(2f, 5f), isCoverPillar = true });
            r1.walls.Add(new WallBlockEntry { position = new Vector2(-4f, -3.5f), size = new Vector2(2f, 5f), isCoverPillar = true });
            r1.walls.Add(new WallBlockEntry { position = new Vector2(6f, 4.5f), size = new Vector2(2f, 7f), isCoverPillar = false });
            r1.walls.Add(new WallBlockEntry { position = new Vector2(6f, -4.5f), size = new Vector2(2f, 7f), isCoverPillar = false });
            r1.machines.Add(new MachineSpawnEntry { machineType = MachineType.SentryTurret, position = new Vector2(0f, 3.2f), startDormant = true });
            r1.machines.Add(new MachineSpawnEntry { machineType = MachineType.SentryTurret, position = new Vector2(2f, -3.2f), startDormant = false });
            r1.machines.Add(new MachineSpawnEntry { machineType = MachineType.SecurityDoor, position = new Vector2(6f, 0f), doorVertical = true });
            r1.batteryCells.Add(new PickupSpawnEntry { position = new Vector2(-6.5f, 5.2f) });
            r1.dataLogs.Add(new DataLogSpawnEntry
            {
                logId = "LOG_01",
                title = "First Anomaly — Dr. Vance",
                body = "06:14 — Sub-zero spore sample escaped Lab 3 containment. It is not targeting crew directly; it has colonized the turret targeting bus.",
                position = new Vector2(-2f, -5.2f)
            });
            EditorUtility.SetDirty(r1);
            list.Add(r1);

            // SECTION 02: CRYO CORRIDOR
            var r2 = CreateOrLoadRoom("Room_02", 1, "SEC-02", "Cryo Corridor", "MODERATE",
                "PATROL DRONES ESCORT YOU WHEN HACKED — WATCH INFECTION", 90f,
                new Vector2(28f, 16f), new Vector2(-11.5f, -4f), new Vector2(11.5f, 4f), false, Vector2.zero);
            r2.walls.Add(new WallBlockEntry { position = new Vector2(-4f, 0f), size = new Vector2(2.2f, 6f), isCoverPillar = true });
            r2.walls.Add(new WallBlockEntry { position = new Vector2(3f, 2f), size = new Vector2(2.2f, 5f), isCoverPillar = true });
            r2.walls.Add(new WallBlockEntry { position = new Vector2(7.5f, -3.25f), size = new Vector2(2f, 9.5f), isCoverPillar = false });
            r2.walls.Add(new WallBlockEntry { position = new Vector2(7.5f, 5.75f), size = new Vector2(2f, 4.5f), isCoverPillar = false });
            r2.machines.Add(new MachineSpawnEntry
            {
                machineType = MachineType.PatrolDrone,
                position = new Vector2(-1f, 4.5f),
                patrolOffsets = new List<Vector2> { Vector2.zero, new Vector2(0f, -9f), new Vector2(4f, -9f) }
            });
            r2.machines.Add(new MachineSpawnEntry { machineType = MachineType.SentryTurret, position = new Vector2(4.5f, -4.2f) });
            r2.machines.Add(new MachineSpawnEntry
            {
                machineType = MachineType.PatrolDrone,
                position = new Vector2(9.5f, -1f),
                patrolOffsets = new List<Vector2> { Vector2.zero, new Vector2(0f, 5f) }
            });
            r2.machines.Add(new MachineSpawnEntry { machineType = MachineType.SecurityDoor, position = new Vector2(7.5f, 2.5f), doorVertical = true });
            r2.batteryCells.Add(new PickupSpawnEntry { position = new Vector2(-7f, 5.5f) });
            r2.batteryCells.Add(new PickupSpawnEntry { position = new Vector2(4.5f, 5.8f) });
            r2.dataLogs.Add(new DataLogSpawnEntry
            {
                logId = "LOG_02",
                title = "Signal Drift",
                body = "09:40 — Overriding infected firmware with field decks works for ~30 seconds before fungal bio-feedback bleeds back into the deck.",
                position = new Vector2(0f, -5.8f)
            });
            EditorUtility.SetDirty(r2);
            list.Add(r2);

            // SECTION 03: SUB-LEVEL RELAY
            var r3 = CreateOrLoadRoom("Room_03", 2, "SEC-03", "Sub-Level Relay", "ELEVATED",
                "CHOOSE YOUR FLANK — HACKED TURRETS CLEAR CROSSFIRE", 105f,
                new Vector2(30f, 18f), new Vector2(-12.5f, 0f), new Vector2(12.5f, 0f), false, Vector2.zero);
            r3.walls.Add(new WallBlockEntry { position = new Vector2(-6f, 0f), size = new Vector2(2f, 5f), isCoverPillar = true });
            r3.walls.Add(new WallBlockEntry { position = new Vector2(0f, 4.5f), size = new Vector2(4f, 2f), isCoverPillar = true });
            r3.walls.Add(new WallBlockEntry { position = new Vector2(0f, -4.5f), size = new Vector2(4f, 2f), isCoverPillar = true });
            r3.walls.Add(new WallBlockEntry { position = new Vector2(8f, 5f), size = new Vector2(2f, 8f), isCoverPillar = false });
            r3.walls.Add(new WallBlockEntry { position = new Vector2(8f, -5f), size = new Vector2(2f, 8f), isCoverPillar = false });
            r3.machines.Add(new MachineSpawnEntry { machineType = MachineType.SentryTurret, position = new Vector2(-1.5f, 2f) });
            r3.machines.Add(new MachineSpawnEntry { machineType = MachineType.SentryTurret, position = new Vector2(-1.5f, -2f) });
            r3.machines.Add(new MachineSpawnEntry
            {
                machineType = MachineType.PatrolDrone,
                position = new Vector2(4f, 5.8f),
                patrolOffsets = new List<Vector2> { Vector2.zero, new Vector2(-6f, 0f) }
            });
            r3.machines.Add(new MachineSpawnEntry
            {
                machineType = MachineType.PatrolDrone,
                position = new Vector2(4f, -5.8f),
                patrolOffsets = new List<Vector2> { Vector2.zero, new Vector2(-6f, 0f) }
            });
            r3.machines.Add(new MachineSpawnEntry { machineType = MachineType.SecurityDoor, position = new Vector2(8f, 0f), doorVertical = true });
            r3.batteryCells.Add(new PickupSpawnEntry { position = new Vector2(-9f, 6f) });
            r3.batteryCells.Add(new PickupSpawnEntry { position = new Vector2(4f, 0f) });
            r3.dataLogs.Add(new DataLogSpawnEntry
            {
                logId = "LOG_03",
                title = "Containment Failure",
                body = "12:05 — Bulkhead seals locked down automatically, trapping automated sentries inside. Manual override is the only route to the core.",
                position = new Vector2(2f, 6.8f)
            });
            EditorUtility.SetDirty(r3);
            list.Add(r3);

            // SECTION 04: BIO-SERVER VAULT
            var r4 = CreateOrLoadRoom("Room_04", 3, "SEC-04", "Bio-Server Vault", "HIGH THREAT",
                "HEAVY SUPPRESSORS HAVE HIGH HP — USE THEM AGAINST DRONES", 115f,
                new Vector2(30f, 18f), new Vector2(-12.5f, -5.5f), new Vector2(12.5f, 5.5f), false, Vector2.zero);
            r4.walls.Add(new WallBlockEntry { position = new Vector2(-5f, -1f), size = new Vector2(2.2f, 6f), isCoverPillar = true });
            r4.walls.Add(new WallBlockEntry { position = new Vector2(1f, 3f), size = new Vector2(2.2f, 5f), isCoverPillar = true });
            r4.walls.Add(new WallBlockEntry { position = new Vector2(1f, -4.5f), size = new Vector2(2.2f, 4f), isCoverPillar = true });
            r4.walls.Add(new WallBlockEntry { position = new Vector2(8.5f, -2.25f), size = new Vector2(2f, 13.5f), isCoverPillar = false });
            r4.walls.Add(new WallBlockEntry { position = new Vector2(8.5f, 7.75f), size = new Vector2(2f, 2.5f), isCoverPillar = false });
            r4.machines.Add(new MachineSpawnEntry { machineType = MachineType.HeavyTurret, position = new Vector2(-1.5f, 0f) });
            r4.machines.Add(new MachineSpawnEntry { machineType = MachineType.SentryTurret, position = new Vector2(5f, 5.5f), startDormant = true });
            r4.machines.Add(new MachineSpawnEntry
            {
                machineType = MachineType.PatrolDrone,
                position = new Vector2(5f, -4f),
                patrolOffsets = new List<Vector2> { Vector2.zero, new Vector2(-6f, 0f), new Vector2(-6f, 8f) }
            });
            r4.machines.Add(new MachineSpawnEntry
            {
                machineType = MachineType.PatrolDrone,
                position = new Vector2(10.5f, 0f),
                patrolOffsets = new List<Vector2> { Vector2.zero, new Vector2(0f, -5f) }
            });
            r4.machines.Add(new MachineSpawnEntry { machineType = MachineType.SecurityDoor, position = new Vector2(8.5f, 5.5f), doorVertical = true });
            r4.batteryCells.Add(new PickupSpawnEntry { position = new Vector2(-9f, 5.8f) });
            r4.batteryCells.Add(new PickupSpawnEntry { position = new Vector2(4.8f, -6.5f) });
            r4.dataLogs.Add(new DataLogSpawnEntry
            {
                logId = "LOG_04",
                title = "Static Bloom",
                body = "14:52 — We named the strain Static Bloom. It feeds on oscillating voltage. Every hack you execute invites more spores into your deck.",
                position = new Vector2(-1.5f, 6.6f)
            });
            EditorUtility.SetDirty(r4);
            list.Add(r4);

            // SECTION 05: COOLANT CONDUIT
            var r5 = CreateOrLoadRoom("Room_05", 4, "SEC-05", "Coolant Conduit", "CRITICAL",
                "CHAIN OVERRIDES CAREFULLY — WAIT FOR INFECTION DECAY", 125f,
                new Vector2(32f, 18f), new Vector2(-13.5f, 0f), new Vector2(13.5f, 0f), false, Vector2.zero);
            r5.walls.Add(new WallBlockEntry { position = new Vector2(-7f, 5f), size = new Vector2(2f, 8f), isCoverPillar = false });
            r5.walls.Add(new WallBlockEntry { position = new Vector2(-7f, -5f), size = new Vector2(2f, 8f), isCoverPillar = false });
            r5.walls.Add(new WallBlockEntry { position = new Vector2(0f, 0f), size = new Vector2(2.4f, 6.5f), isCoverPillar = true });
            r5.walls.Add(new WallBlockEntry { position = new Vector2(8f, 5f), size = new Vector2(2f, 8f), isCoverPillar = false });
            r5.walls.Add(new WallBlockEntry { position = new Vector2(8f, -5f), size = new Vector2(2f, 8f), isCoverPillar = false });
            r5.machines.Add(new MachineSpawnEntry { machineType = MachineType.SecurityDoor, position = new Vector2(-7f, 0f), doorVertical = true });
            r5.machines.Add(new MachineSpawnEntry { machineType = MachineType.HeavyTurret, position = new Vector2(3.5f, 4.5f) });
            r5.machines.Add(new MachineSpawnEntry { machineType = MachineType.SentryTurret, position = new Vector2(3.5f, -4.5f) });
            r5.machines.Add(new MachineSpawnEntry
            {
                machineType = MachineType.PatrolDrone,
                position = new Vector2(-3f, 5.2f),
                patrolOffsets = new List<Vector2> { Vector2.zero, new Vector2(0f, -10.4f) }
            });
            r5.machines.Add(new MachineSpawnEntry
            {
                machineType = MachineType.PatrolDrone,
                position = new Vector2(10.5f, -4f),
                patrolOffsets = new List<Vector2> { Vector2.zero, new Vector2(0f, 8f) }
            });
            r5.machines.Add(new MachineSpawnEntry { machineType = MachineType.SecurityDoor, position = new Vector2(8f, 0f), doorVertical = true });
            r5.batteryCells.Add(new PickupSpawnEntry { position = new Vector2(-10.5f, 6.2f) });
            r5.batteryCells.Add(new PickupSpawnEntry { position = new Vector2(0f, -6.5f) });
            r5.dataLogs.Add(new DataLogSpawnEntry
            {
                logId = "LOG_05",
                title = "Evacuation Order",
                body = "17:19 — Helicopter lift-off complete. Reactor Core still online. If the spore reaches the main grid, Mt. Kestrel goes dark forever.",
                position = new Vector2(0f, 6.5f)
            });
            EditorUtility.SetDirty(r5);
            list.Add(r5);

            // SECTION 06: CORE REACTOR CHAMBER
            var r6 = CreateOrLoadRoom("Room_06", 5, "SEC-06", "Core Reactor Chamber", "FINAL OVERRIDE",
                "REACH THE CENTRAL REACTOR AND PRESS [E] TO SHUT IT DOWN", 140f,
                new Vector2(32f, 20f), new Vector2(-13.5f, 0f), new Vector2(13.5f, 0f), true, new Vector2(2f, 0f));
            r6.walls.Add(new WallBlockEntry { position = new Vector2(-4.5f, 4.5f), size = new Vector2(2.2f, 3.5f), isCoverPillar = true });
            r6.walls.Add(new WallBlockEntry { position = new Vector2(-4.5f, -4.5f), size = new Vector2(2.2f, 3.5f), isCoverPillar = true });
            r6.walls.Add(new WallBlockEntry { position = new Vector2(8.5f, 4.5f), size = new Vector2(2.2f, 3.5f), isCoverPillar = true });
            r6.walls.Add(new WallBlockEntry { position = new Vector2(8.5f, -4.5f), size = new Vector2(2.2f, 3.5f), isCoverPillar = true });
            r6.machines.Add(new MachineSpawnEntry { machineType = MachineType.HeavyTurret, position = new Vector2(-1f, 6f), startDormant = true });
            r6.machines.Add(new MachineSpawnEntry { machineType = MachineType.HeavyTurret, position = new Vector2(-1f, -6f), startDormant = true });
            r6.machines.Add(new MachineSpawnEntry { machineType = MachineType.SentryTurret, position = new Vector2(6.5f, 0f) });
            r6.machines.Add(new MachineSpawnEntry
            {
                machineType = MachineType.PatrolDrone,
                position = new Vector2(2f, 6.8f),
                patrolOffsets = new List<Vector2> { Vector2.zero, new Vector2(8f, 0f), new Vector2(8f, -13.6f), new Vector2(0f, -13.6f) }
            });
            r6.batteryCells.Add(new PickupSpawnEntry { position = new Vector2(-10f, 6.8f) });
            r6.batteryCells.Add(new PickupSpawnEntry { position = new Vector2(-10f, -6.8f) });
            r6.batteryCells.Add(new PickupSpawnEntry { position = new Vector2(11.5f, 6.8f) });
            r6.dataLogs.Add(new DataLogSpawnEntry
            {
                logId = "LOG_06",
                title = "Final Override — Chief Engineer",
                body = "19:00 — Shutdown requires 22 seconds of manual containment lock. Turn the room's own defenses against the surge. Good luck.",
                position = new Vector2(-8.5f, 0f)
            });
            EditorUtility.SetDirty(r6);
            list.Add(r6);

            return list;
        }

        private static RoomData CreateOrLoadRoom(string assetName, int index, string code, string roomName, string diff,
            string briefing, float par, Vector2 size, Vector2 spawn, Vector2 exit, bool hasReactor, Vector2 reactorPos)
        {
            string path = $"{SO_DIR}/{assetName}.asset";
            var rd = AssetDatabase.LoadAssetAtPath<RoomData>(path);
            if (rd == null)
            {
                rd = ScriptableObject.CreateInstance<RoomData>();
                AssetDatabase.CreateAsset(rd, path);
            }
            rd.roomIndex = index;
            rd.sectionCode = code;
            rd.roomName = roomName;
            rd.sceneName = assetName;
            rd.difficultyTag = diff;
            rd.briefingNote = briefing;
            rd.parTime = par;
            rd.roomSize = size;
            rd.playerSpawn = spawn;
            rd.exitPosition = exit;
            rd.hasReactorCore = hasReactor;
            rd.reactorPosition = reactorPos;
            rd.machines = new List<MachineSpawnEntry>();
            rd.batteryCells = new List<PickupSpawnEntry>();
            rd.dataLogs = new List<DataLogSpawnEntry>();
            rd.walls = new List<WallBlockEntry>();
            return rd;
        }

        private static RoomCatalog CreateRoomCatalog(List<RoomData> rooms)
        {
            string path = $"{SO_DIR}/RoomCatalog.asset";
            var cat = AssetDatabase.LoadAssetAtPath<RoomCatalog>(path);
            if (cat == null)
            {
                cat = ScriptableObject.CreateInstance<RoomCatalog>();
                AssetDatabase.CreateAsset(cat, path);
            }
            cat.rooms = new List<RoomData>(rooms);
            EditorUtility.SetDirty(cat);
            return cat;
        }

        // -------------------------------------------------------------------
        // UI Helpers (Obsidian + Molten Gold + Ivory + Bio-Magenta Theme)
        // -------------------------------------------------------------------
        private static readonly Color ColBgDark = new Color(0.052f, 0.042f, 0.068f, 0.94f);
        private static readonly Color ColPanel = new Color(0.075f, 0.060f, 0.098f, 0.88f);
        private static readonly Color ColBtn = new Color(0.095f, 0.078f, 0.120f, 0.72f);
        private static readonly Color ColBorder = new Color(0.75f, 0.56f, 0.26f, 0.45f);
        private static readonly Color ColTextMain = new Color(0.96f, 0.94f, 0.90f, 1f);
        private static readonly Color ColTextMuted = new Color(0.68f, 0.63f, 0.66f, 1f);
        private static readonly Color ColCyan = new Color(1.0f, 0.72f, 0.05f, 1f);    // Molten Gold
        private static readonly Color ColMint = new Color(0.02f, 0.96f, 0.61f, 1f);    // Electric Jade
        private static readonly Color ColAmber = new Color(0.98f, 0.84f, 0.44f, 1f);   // Warm Gold-Ivory
        private static readonly Color ColCoral = new Color(1.0f, 0.165f, 0.427f, 1f);  // Bio-Magenta

        private static Canvas CreateScreenCanvas(string name)
        {
            GameObject go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() != null) return;
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        private static RectTransform CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta, Color bgColor, bool addBorder = true)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            var img = go.AddComponent<Image>();
            img.sprite = LoadSprite("ui_panel_9slice.png");
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            if (addBorder)
            {
                var ol = go.AddComponent<Outline>();
                ol.effectColor = ColBorder;
                ol.effectDistance = new Vector2(1.5f, -1.5f);
            }
            return rt;
        }

        private static Text CreateText(Transform parent, string name, string content, Font font, int size,
            Color color, TextAnchor align, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 sizeDelta, FontStyle style = FontStyle.Normal)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;

            var t = go.AddComponent<Text>();
            t.text = content;
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private static Button CreateButton(Transform parent, string name, string label, Font font, int fontSize,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 sizeDelta, Color accentBarColor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;

            var img = go.AddComponent<Image>();
            img.sprite = LoadSprite("ui_button_9slice.png");
            img.type = Image.Type.Sliced;
            img.color = ColBtn;

            var ol = go.AddComponent<Outline>();
            ol.effectColor = ColBorder;
            ol.effectDistance = new Vector2(1.2f, -1.2f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            var hover = go.AddComponent<UIHoverAudio>();
            hover.targetGraphic = img;
            hover.borderOutline = ol;
            hover.normalColor = ColBtn;
            hover.hoverColor = new Color(0.20f, 0.14f, 0.08f, 0.94f);
            hover.normalBorderColor = ColBorder;
            hover.hoverBorderColor = accentBarColor;

            // Crisp left accent strip
            GameObject strip = new GameObject("Accent");
            strip.transform.SetParent(go.transform, false);
            var srt = strip.AddComponent<RectTransform>();
            srt.anchorMin = new Vector2(0f, 0.15f);
            srt.anchorMax = new Vector2(0f, 0.85f);
            srt.anchoredPosition = new Vector2(8f, 0f);
            srt.sizeDelta = new Vector2(4f, 0f);
            var simg = strip.AddComponent<Image>();
            simg.sprite = LoadSprite("ui_white.png");
            simg.color = accentBarColor;

            CreateText(go.transform, "Label", label, font, fontSize, ColTextMain, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(22f, 0f), new Vector2(-30f, 0f), FontStyle.Bold);

            return btn;
        }

        private static (Image fill, Text valueText) CreateHudBar(Transform parent, string label, Color fillColor, float yOffset, Font font)
        {
            CreateText(parent, $"{label}_Title", label, font, 14, ColTextMuted, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, yOffset), new Vector2(160f, 20f), FontStyle.Bold);

            Text valTxt = CreateText(parent, $"{label}_Val", "100%", font, 14, ColTextMain, TextAnchor.MiddleRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, yOffset), new Vector2(100f, 20f), FontStyle.Bold);

            GameObject bgGo = new GameObject($"{label}_Track");
            bgGo.transform.SetParent(parent, false);
            var bgrt = bgGo.AddComponent<RectTransform>();
            bgrt.anchorMin = new Vector2(0f, 1f);
            bgrt.anchorMax = new Vector2(1f, 1f);
            bgrt.anchoredPosition = new Vector2(0f, yOffset - 18f);
            bgrt.sizeDelta = new Vector2(-32f, 10f);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = LoadSprite("ui_white.png");
            bgImg.color = new Color(0.04f, 0.055f, 0.07f, 0.95f);

            GameObject fillGo = new GameObject($"{label}_Fill");
            fillGo.transform.SetParent(bgGo.transform, false);
            var frt = fillGo.AddComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.sprite = LoadSprite("ui_white.png");
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.color = fillColor;

            return (fillImg, valTxt);
        }

        private static Slider CreateStyledSlider(Transform parent, string name, Vector2 pos, Font font, string labelText, out Text valText)
        {
            CreateText(parent, $"{name}_Label", labelText, font, 18, ColTextMain, TextAnchor.MiddleLeft,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos + new Vector2(-115f, 26f), new Vector2(260f, 26f), FontStyle.Bold);
            valText = CreateText(parent, $"{name}_Pct", "80%", font, 18, ColCyan, TextAnchor.MiddleRight,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos + new Vector2(150f, 26f), new Vector2(100f, 26f), FontStyle.Bold);

            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var rt = root.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(400f, 24f);

            GameObject bg = new GameObject("Background");
            bg.transform.SetParent(root.transform, false);
            var bgrt = bg.AddComponent<RectTransform>();
            bgrt.anchorMin = new Vector2(0f, 0.3f);
            bgrt.anchorMax = new Vector2(1f, 0.7f);
            bgrt.offsetMin = Vector2.zero;
            bgrt.offsetMax = Vector2.zero;
            var bgImg = bg.AddComponent<Image>();
            bgImg.sprite = LoadSprite("ui_white.png");
            bgImg.color = new Color(0.05f, 0.07f, 0.09f, 1f);

            GameObject fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(root.transform, false);
            var fart = fillArea.AddComponent<RectTransform>();
            fart.anchorMin = new Vector2(0f, 0.3f);
            fart.anchorMax = new Vector2(1f, 0.7f);
            fart.offsetMin = Vector2.zero;
            fart.offsetMax = Vector2.zero;

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            var frt = fill.AddComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            var fillImg = fill.AddComponent<Image>();
            fillImg.sprite = LoadSprite("ui_white.png");
            fillImg.color = ColCyan;

            GameObject handleArea = new GameObject("HandleArea");
            handleArea.transform.SetParent(root.transform, false);
            var hart = handleArea.AddComponent<RectTransform>();
            hart.anchorMin = Vector2.zero;
            hart.anchorMax = Vector2.one;
            hart.offsetMin = Vector2.zero;
            hart.offsetMax = Vector2.zero;

            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            var hrt = handle.AddComponent<RectTransform>();
            hrt.sizeDelta = new Vector2(16f, 26f);
            var himg = handle.AddComponent<Image>();
            himg.sprite = LoadSprite("ui_white.png");
            himg.color = ColTextMain;

            var slider = root.AddComponent<Slider>();
            slider.fillRect = frt;
            slider.handleRect = hrt;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.8f;
            return slider;
        }

        // -------------------------------------------------------------------
        // Main Menu Scene
        // -------------------------------------------------------------------
        private static string BuildMainMenuScene(Font font, VolumeProfile postProfile, GameObject gmPrefab, GameObject amPrefab, Material litMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EnsureEventSystem();

            PrefabUtility.InstantiatePrefab(amPrefab);
            PrefabUtility.InstantiatePrefab(gmPrefab);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.2f;
            cam.backgroundColor = new Color(0.045f, 0.06f, 0.08f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camGo.AddComponent<AudioListener>();

            GameObject volGo = new GameObject("GlobalVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.profile = postProfile;

            GameObject gLightGo = new GameObject("GlobalLight2D");
            var gLight = gLightGo.AddComponent<Light2D>();
            gLight.lightType = Light2D.LightType.Global;
            gLight.color = new Color(0.55f, 0.46f, 0.60f);
            gLight.intensity = 0.52f;

            // Obsidian floor backdrop
            GameObject floorGo = new GameObject("MenuFloor");
            var floorSr = floorGo.AddComponent<SpriteRenderer>();
            floorSr.sprite = LoadSprite("floor_tile.png");
            floorSr.drawMode = SpriteDrawMode.Tiled;
            floorSr.size = new Vector2(28f, 16f);
            floorSr.material = litMat;
            floorSr.color = new Color(0.80f, 0.74f, 0.85f, 1f);
            floorSr.sortingOrder = -10;

            // Live animated Reactor & Drone diorama on right side
            GameObject bgFx = new GameObject("MenuBackgroundFX");
            bgFx.transform.position = new Vector3(3.4f, -0.2f, 0f);
            var fxComp = bgFx.AddComponent<MenuBackgroundFX>();

            GameObject core = new GameObject("SchematicCore");
            core.transform.SetParent(bgFx.transform, false);
            core.transform.localScale = new Vector3(2.0f, 2.0f, 1f);
            var coreSr = core.AddComponent<SpriteRenderer>();
            coreSr.sprite = LoadSprite("reactor_core.png");
            coreSr.color = new Color(0.75f, 0.65f, 0.72f, 0.95f);
            coreSr.material = litMat;

            GameObject coreGlow = new GameObject("CorePulse");
            coreGlow.transform.SetParent(bgFx.transform, false);
            coreGlow.transform.localScale = new Vector3(2.1f, 2.1f, 1f);
            var glowSr = coreGlow.AddComponent<SpriteRenderer>();
            glowSr.sprite = LoadSprite("glow_soft.png");
            glowSr.color = new Color(1.0f, 0.18f, 0.46f, 0.62f);

            GameObject outerRing = new GameObject("OuterRing");
            outerRing.transform.SetParent(bgFx.transform, false);
            outerRing.transform.localScale = new Vector3(2.65f, 2.65f, 1f);
            var outerSr = outerRing.AddComponent<SpriteRenderer>();
            outerSr.sprite = LoadSprite("range_ring.png");
            outerSr.color = new Color(1.0f, 0.72f, 0.05f, 0.45f);

            GameObject innerRing = new GameObject("InnerRing");
            innerRing.transform.SetParent(bgFx.transform, false);
            innerRing.transform.localScale = new Vector3(3.35f, 3.35f, 1f);
            var innerSr = innerRing.AddComponent<SpriteRenderer>();
            innerSr.sprite = LoadSprite("reticle_ring.png");
            innerSr.color = new Color(0.02f, 0.96f, 0.61f, 0.36f);

            // Orbiting Patrol Drone silhouette on outer ring
            GameObject orbDrone = new GameObject("MenuOrbitDrone");
            orbDrone.transform.SetParent(outerRing.transform, false);
            orbDrone.transform.localPosition = new Vector3(1.9f, 0f, 0f);
            orbDrone.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            orbDrone.transform.localScale = new Vector3(0.32f, 0.32f, 1f);
            var odSr = orbDrone.AddComponent<SpriteRenderer>();
            odSr.sprite = LoadSprite("drone_chassis.png");
            odSr.material = litMat;

            var menuLight = AddPointLight(bgFx, "MenuCoreLight", new Color(1.0f, 0.72f, 0.18f), 1.6f, 10.5f);
            AddPointLight(bgFx, "MenuSporeLight", new Color(1.0f, 0.16f, 0.46f), 1.15f, 6.2f);
            fxComp.rotatingRingOuter = outerRing.transform;
            fxComp.rotatingRingInner = innerRing.transform;
            fxComp.coreLight = menuLight;

            var sporeAmb = AddBurstParticleSystem(bgFx, "AmbientSpores", new Color(1.0f, 0.24f, 0.52f, 0.65f), 85, 5.5f, 0.55f, 0.095f, LoadSprite("particle_spore.png"));
            var smMain = sporeAmb.main;
            smMain.loop = true;
            smMain.playOnAwake = true;
            var smEm = sporeAmb.emission;
            smEm.rateOverTime = 16f;
            var smShape = sporeAmb.shape;
            smShape.radius = 8f;

            // Main Menu Canvas (Open Editorial Layout — NO clunky sidebar box!)
            Canvas canvas = CreateScreenCanvas("MainMenuCanvas");
            var mmc = canvas.gameObject.AddComponent<MainMenuController>();

            // Smooth horizontal left dark scrim (fades cleanly to transparent over the live diorama)
            GameObject scrimGo = new GameObject("LeftGradientScrim");
            scrimGo.transform.SetParent(canvas.transform, false);
            var scrt = scrimGo.AddComponent<RectTransform>();
            scrt.anchorMin = new Vector2(0f, 0f); scrt.anchorMax = new Vector2(0.62f, 1f);
            scrt.offsetMin = Vector2.zero; scrt.offsetMax = Vector2.zero;
            var scImg = scrimGo.AddComponent<Image>();
            scImg.sprite = LoadSprite("ui_gradient_left.png");
            scImg.color = new Color(0.035f, 0.025f, 0.048f, 0.95f);
            scImg.raycastTarget = false;

            // Top telemetry bar across screen
            CreateText(canvas.transform, "Subtag", "MT. KESTREL RESEARCH FACILITY  //  EC-334", font, 14, ColCyan,
                TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(88f, -44f), new Vector2(-40f, 24f), FontStyle.Bold);
            fxComp.liveTelemetryText = CreateText(canvas.transform, "TelemetryStrip",
                "STATION LINK: ISOLATED  //  SPORE DENSITY: 82.4%  //  REACTOR: CRITICAL", font, 14, ColCoral,
                TextAnchor.MiddleRight, new Vector2(0.4f, 1f), new Vector2(1f, 1f), new Vector2(-56f, -44f), new Vector2(-40f, 24f), FontStyle.Bold);

            // Dramatic Two-Tone Editorial Hero Title (Floating directly over open scrim!)
            CreateText(canvas.transform, "TitleTop", "STATIC", font, 82, ColTextMain,
                TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(360f, -135f), new Vector2(560f, 88f), FontStyle.Bold);
            CreateText(canvas.transform, "TitleBottom", "BLOOM", font, 82, ColCyan,
                TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(360f, -210f), new Vector2(560f, 88f), FontStyle.Bold);

            GameObject ruleGo = new GameObject("TitleRule");
            ruleGo.transform.SetParent(canvas.transform, false);
            var ruleRt = ruleGo.AddComponent<RectTransform>();
            ruleRt.anchorMin = new Vector2(0f, 1f); ruleRt.anchorMax = new Vector2(0f, 1f);
            ruleRt.anchoredPosition = new Vector2(215f, -262f); ruleRt.sizeDelta = new Vector2(270f, 3f);
            var ruleImg = ruleGo.AddComponent<Image>();
            ruleImg.sprite = LoadSprite("ui_white.png");
            ruleImg.color = ColMint;

            CreateText(canvas.transform, "Tagline", "INFILTRATE  ·  OVERRIDE  ·  SHUT DOWN THE CORE", font, 15, ColTextMuted,
                TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(360f, -290f), new Vector2(560f, 26f), FontStyle.Bold);

            // Borderless floating menu stack
            GameObject btnStack = new GameObject("MainButtonsPanel");
            btnStack.transform.SetParent(canvas.transform, false);
            var bsrt = btnStack.AddComponent<RectTransform>();
            bsrt.anchorMin = new Vector2(0f, 0.5f); bsrt.anchorMax = new Vector2(0f, 0.5f);
            bsrt.anchoredPosition = new Vector2(290f, -125f); bsrt.sizeDelta = new Vector2(420f, 360f);
            mmc.mainButtonsPanel = btnStack;

            Button bDeploy = CreateButton(btnStack.transform, "BtnDeploy", "01   DEPLOY TO SECTOR 01", font, 19,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(410f, 56f), ColCyan);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(bDeploy.onClick, mmc.OnDeployClicked);

            Button bSections = CreateButton(btnStack.transform, "BtnSections", "02   SELECT SECTOR (01–06)", font, 18,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -102f), new Vector2(410f, 52f), ColMint);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(bSections.onClick, mmc.OnOpenSectionSelect);

            Button bArchive = CreateButton(btnStack.transform, "BtnArchive", "03   STATION LOG ARCHIVE", font, 18,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -166f), new Vector2(410f, 52f), ColAmber);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(bArchive.onClick, mmc.OnOpenArchive);

            Button bSettings = CreateButton(btnStack.transform, "BtnSettings", "04   AUDIO & CONTROLS", font, 18,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -230f), new Vector2(410f, 52f), ColTextMuted);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(bSettings.onClick, mmc.OnOpenSettings);

            Button bQuit = CreateButton(btnStack.transform, "BtnQuit", "05   EXIT TO DESKTOP", font, 17,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -294f), new Vector2(410f, 48f), ColCoral);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(bQuit.onClick, mmc.OnQuitClicked);

            // Section Select Panel
            RectTransform secPanel = CreatePanel(canvas.transform, "SectionSelectPanel", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(310f, -110f), new Vector2(460f, 450f), ColPanel);
            mmc.sectionSelectPanel = secPanel.gameObject;
            CreateText(secPanel, "SecHeader", "SELECT DEPLOYMENT SECTOR", font, 18, ColCyan, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -30f), new Vector2(-44f, 30f), FontStyle.Bold);
            string[] secNames = {
                "01 // AIRLOCK RECEIVING", "02 // CRYO CORRIDOR", "03 // SUB-LEVEL RELAY",
                "04 // BIO-SERVER VAULT", "05 // COOLANT CONDUIT", "06 // CORE REACTOR CHAMBER"
            };
            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                Button sb = CreateButton(secPanel, $"BtnSec_{i}", secNames[i], font, 16,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -80f - i * 52f), new Vector2(415f, 44f), i == 5 ? ColCoral : ColCyan);
                UnityEditor.Events.UnityEventTools.AddIntPersistentListener(sb.onClick, mmc.OnSelectSection, idx);
            }
            Button secBack = CreateButton(secPanel, "BtnSecBack", "BACK", font, 17,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(200f, 42f), ColTextMuted);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(secBack.onClick, mmc.ShowHome);
            secPanel.gameObject.SetActive(false);

            // Settings Panel
            RectTransform setPanel = CreatePanel(canvas.transform, "SettingsPanel", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(310f, -110f), new Vector2(460f, 420f), ColPanel);
            mmc.settingsPanel = setPanel.gameObject;
            var volSet = setPanel.gameObject.AddComponent<VolumeSettings>();
            CreateText(setPanel, "SetHeader", "AUDIO & FIELD CONTROLS", font, 18, ColCyan, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -30f), new Vector2(-44f, 30f), FontStyle.Bold);
            Slider mSlider = CreateStyledSlider(setPanel, "MusicSlider", new Vector2(0f, 88f), font, "SOUNDTRACK", out Text mPct);
            Slider sSlider = CreateStyledSlider(setPanel, "SfxSlider", new Vector2(0f, 12f), font, "TACTICAL SFX", out Text sPct);
            volSet.musicSlider = mSlider;
            volSet.sfxSlider = sSlider;
            volSet.musicPercentText = mPct;
            volSet.sfxPercentText = sPct;
            UnityEditor.Events.UnityEventTools.AddPersistentListener(mSlider.onValueChanged, volSet.OnMusicVolumeChanged);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(sSlider.onValueChanged, volSet.OnSfxVolumeChanged);

            CreateText(setPanel, "ControlsInfo",
                "MOVE: WASD / ARROWS    DASH: LEFT SHIFT\n" +
                "HACK MACHINE: HOLD LMB OR SPACE\n" +
                "INTERACT (REACTOR): E    PAUSE: ESC",
                font, 15, ColTextMuted, TextAnchor.MiddleLeft,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -82f), new Vector2(410f, 92f));
            Button setBack = CreateButton(setPanel, "BtnSetBack", "BACK", font, 17,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(200f, 42f), ColTextMuted);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(setBack.onClick, mmc.ShowHome);
            setPanel.gameObject.SetActive(false);

            // Archive Panel
            RectTransform arcPanel = CreatePanel(canvas.transform, "ArchivePanel", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(310f, -110f), new Vector2(480f, 450f), ColPanel);
            mmc.archivePanel = arcPanel.gameObject;
            CreateText(arcPanel, "ArcHeader", "DECRYPTED DATA LOGS", font, 18, ColAmber, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -30f), new Vector2(-44f, 30f), FontStyle.Bold);
            mmc.archiveBodyText = CreateText(arcPanel, "ArcBody", "", font, 14, ColTextMain, TextAnchor.UpperLeft,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(435f, 315f));
            Button arcBack = CreateButton(arcPanel, "BtnArcBack", "BACK", font, 17,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(200f, 42f), ColTextMuted);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(arcBack.onClick, mmc.ShowHome);
            arcPanel.gameObject.SetActive(false);

            // Bottom control legend
            CreateText(canvas.transform, "Footer", "WASD MOVE   ·   SHIFT DASH   ·   HOLD LMB / SPACE TO HACK   ·   E INTERACT", font, 13, ColTextMuted,
                TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(88f, 36f), new Vector2(-180f, 24f), FontStyle.Bold);

            string scenePath = $"{SCENE_DIR}/MainMenu.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            return scenePath;
        }

        // -------------------------------------------------------------------
        // Room Scenes (Sections 01..06)
        // -------------------------------------------------------------------
        private static string BuildRoomScene(
            RoomData room, RoomCatalog catalog, Dictionary<MachineType, MachineData> machineDataMap,
            GameObject projPrefab, GameObject playerPrefab, GameObject batteryPrefab, GameObject logPrefab,
            GameObject exitPrefab, GameObject reactorPrefab, GameObject wallPrefab, GameObject pillarPrefab,
            GameObject gmPrefab, GameObject amPrefab, Font font, VolumeProfile postProfile, Material litMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EnsureEventSystem();

            PrefabUtility.InstantiatePrefab(amPrefab);
            PrefabUtility.InstantiatePrefab(gmPrefab);

            // Camera Rig
            GameObject camRig = new GameObject("CameraRig");
            var camFollow = camRig.AddComponent<CameraFollow>();

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(camRig.transform, false);
            camGo.transform.localPosition = Vector3.zero;
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.4f;
            cam.backgroundColor = new Color(0.032f, 0.024f, 0.042f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<ScreenShake>();

            GameObject volGo = new GameObject("GlobalVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.profile = postProfile;

            GameObject gLightGo = new GameObject("GlobalLight2D");
            var gLight = gLightGo.AddComponent<Light2D>();
            gLight.lightType = Light2D.LightType.Global;
            gLight.color = new Color(0.58f, 0.48f, 0.64f);
            gLight.intensity = 0.52f;

            // Shared WorldEffects (shockwaves, impact sparks, floating damage/hack text)
            GameObject wfxGo = new GameObject("WorldEffects");
            var wfx = wfxGo.AddComponent<WorldEffects>();
            wfx.shockwaveSprite = LoadSprite("shockwave_ring.png");
            wfx.worldFont = font;
            wfx.sharedImpactParticles = AddBurstParticleSystem(wfxGo, "ImpactSparks", Color.white, 64, 0.32f, 4.6f, 0.13f, LoadSprite("particle_spark.png"));

            // Tiled Industrial Floor
            GameObject floorGo = new GameObject("Floor");
            var floorSr = floorGo.AddComponent<SpriteRenderer>();
            floorSr.sprite = LoadSprite("floor_tile.png");
            floorSr.drawMode = SpriteDrawMode.Tiled;
            floorSr.size = room.roomSize;
            floorSr.material = litMat;
            floorSr.sortingOrder = -10;

            // Atmospheric Spore Clusters + Hazard Floor Markings
            GameObject dressingParent = new GameObject("AtmosphereDressing");
            DecorateRoom(dressingParent.transform, room, litMat);

            // Ambient drifting spore motes
            var ambSpore = AddBurstParticleSystem(floorGo, "RoomSporeAmbience", new Color(0.95f, 0.28f, 0.42f, 0.45f), 70, 5.5f, 0.42f, 0.085f, LoadSprite("particle_spore.png"));
            var ambMain = ambSpore.main;
            ambMain.loop = true;
            ambMain.playOnAwake = true;
            var ambEm = ambSpore.emission;
            ambEm.rateOverTime = 9f;
            var ambSh = ambSpore.shape;
            ambSh.shapeType = ParticleSystemShapeType.Rectangle;
            ambSh.scale = new Vector3(room.roomSize.x - 2f, room.roomSize.y - 2f, 1f);

            // Outer Perimeter Walls + Interior Cover Blocks
            GameObject wallsParent = new GameObject("Architecture");
            BuildPerimeterWalls(wallsParent.transform, room.roomSize, wallPrefab);
            foreach (var w in room.walls)
            {
                GameObject block = (GameObject)PrefabUtility.InstantiatePrefab(w.isCoverPillar ? pillarPrefab : wallPrefab, wallsParent.transform);
                block.transform.position = w.position;
                block.transform.localScale = new Vector3(w.size.x * 0.5f, w.size.y * 0.5f, 1f);
            }

            // Player, Exit, Reactor
            GameObject playerGo = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerGo.transform.position = room.playerSpawn;

            GameObject exitGo = (GameObject)PrefabUtility.InstantiatePrefab(exitPrefab);
            exitGo.transform.position = room.exitPosition;

            GameObject reactorGo = (GameObject)PrefabUtility.InstantiatePrefab(reactorPrefab);
            reactorGo.transform.position = room.reactorPosition;
            reactorGo.SetActive(room.hasReactorCore);

            // Machine Factory + RoomController
            GameObject roomMgrGo = new GameObject("RoomController");
            var mf = roomMgrGo.AddComponent<MachineFactory>();
            mf.machineConfigs = new List<MachineData>(machineDataMap.Values);
            mf.projectilePrefab = projPrefab;
            mf.wallLayerMask = LayerMask.GetMask("Wall");

            var rc = roomMgrGo.AddComponent<RoomController>();
            rc.roomData = room;
            rc.machineFactory = mf;
            rc.cameraFollow = camFollow;
            rc.player = playerGo.GetComponent<PlayerController>();
            rc.exitTrigger = exitGo.GetComponent<ExitTrigger>();
            rc.reactorCore = reactorGo.GetComponent<ReactorCore>();
            rc.batteryPickupPrefab = batteryPrefab;
            rc.dataLogPickupPrefab = logPrefab;
            rc.wallBlockPrefab = wallPrefab;
            rc.coverPillarPrefab = pillarPrefab;

            // Build Gameplay HUD, Pause, and Result UI
            BuildGameplayUI(font);

            string scenePath = $"{SCENE_DIR}/{room.sceneName}.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            return scenePath;
        }

        private static void DecorateRoom(Transform parent, RoomData room, Material litMat)
        {
            float hx = room.roomSize.x * 0.5f - 1.5f;
            float hy = room.roomSize.y * 0.5f - 1.5f;
            Vector2[] cornerPatches = {
                new Vector2(-hx, hy), new Vector2(hx, hy),
                new Vector2(-hx, -hy), new Vector2(hx, -hy)
            };

            Sprite sporeSprite = LoadSprite("spore_cluster.png");
            Sprite hazardSprite = LoadSprite("hazard_stripe.png");

            for (int i = 0; i < cornerPatches.Length; i++)
            {
                GameObject sp = new GameObject($"SporeCluster_{i}");
                sp.transform.SetParent(parent, false);
                sp.transform.position = cornerPatches[i];
                sp.transform.rotation = Quaternion.Euler(0f, 0f, i * 90f + 25f);
                sp.transform.localScale = new Vector3(1.1f, 1.1f, 1f);
                var sr = sp.AddComponent<SpriteRenderer>();
                sr.sprite = sporeSprite;
                sr.material = litMat;
                sr.sortingOrder = -5;
                AddPointLight(sp, "SporeGlow", new Color(1.0f, 0.16f, 0.48f), 0.90f, 4.2f);
            }

            // Hazard stripes near doors & exit
            if (!room.hasReactorCore)
            {
                SpawnHazardDecal(parent, hazardSprite, room.exitPosition + new Vector2(-1.4f, 0f), 90f);
            }
            else
            {
                SpawnHazardDecal(parent, hazardSprite, room.reactorPosition + new Vector2(-2.4f, 0f), 90f);
                SpawnHazardDecal(parent, hazardSprite, room.reactorPosition + new Vector2(2.4f, 0f), 90f);
            }

            foreach (var m in room.machines)
            {
                if (m.machineType == MachineType.SecurityDoor)
                {
                    SpawnHazardDecal(parent, hazardSprite, m.position + new Vector2(-0.9f, 0f), 90f);
                    SpawnHazardDecal(parent, hazardSprite, m.position + new Vector2(0.9f, 0f), 90f);
                }
            }
        }

        private static void SpawnHazardDecal(Transform parent, Sprite sprite, Vector2 pos, float rotZ)
        {
            if (sprite == null) return;
            GameObject go = new GameObject("HazardDecal");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, rotZ);
            go.transform.localScale = new Vector3(0.9f, 0.8f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = -4;
        }

        private static void BuildPerimeterWalls(Transform parent, Vector2 size, GameObject wallPrefab)
        {
            float hx = size.x * 0.5f;
            float hy = size.y * 0.5f;
            // Top & Bottom
            SpawnWallSpan(parent, wallPrefab, new Vector2(0f, hy + 0.5f), new Vector2(size.x + 2f, 1f));
            SpawnWallSpan(parent, wallPrefab, new Vector2(0f, -hy - 0.5f), new Vector2(size.x + 2f, 1f));
            // Left & Right
            SpawnWallSpan(parent, wallPrefab, new Vector2(-hx - 0.5f, 0f), new Vector2(1f, size.y));
            SpawnWallSpan(parent, wallPrefab, new Vector2(hx + 0.5f, 0f), new Vector2(1f, size.y));
        }

        private static void SpawnWallSpan(Transform parent, GameObject wallPrefab, Vector2 pos, Vector2 worldSize)
        {
            GameObject w = (GameObject)PrefabUtility.InstantiatePrefab(wallPrefab, parent);
            w.transform.position = pos;
            w.transform.localScale = new Vector3(worldSize.x * 0.5f, worldSize.y * 0.5f, 1f);
        }

        private static List<Image> CreateSegmentedBar(Transform parent, string label, int segmentCount, Color fillColor, float yOffset, Font font, out Text valueText)
        {
            CreateText(parent, $"{label}_Title", label, font, 13, ColTextMuted, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, yOffset), new Vector2(180f, 18f), FontStyle.Bold);

            valueText = CreateText(parent, $"{label}_Val", "100%", font, 14, ColTextMain, TextAnchor.MiddleRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, yOffset), new Vector2(90f, 18f), FontStyle.Bold);

            GameObject row = new GameObject($"{label}_Segments");
            row.transform.SetParent(parent, false);
            var rrt = row.AddComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0f, 1f);
            rrt.anchorMax = new Vector2(1f, 1f);
            rrt.anchoredPosition = new Vector2(0f, yOffset - 19f);
            rrt.sizeDelta = new Vector2(-36f, 14f);

            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            var list = new List<Image>();
            Sprite segSprite = LoadSprite("ui_segment_cell.png");
            for (int i = 0; i < segmentCount; i++)
            {
                GameObject cell = new GameObject($"Cell_{i}");
                cell.transform.SetParent(row.transform, false);
                var img = cell.AddComponent<Image>();
                img.sprite = segSprite;
                img.color = fillColor;
                list.Add(img);
            }
            return list;
        }

        private static void BuildGameplayUI(Font font)
        {
            Canvas canvas = CreateScreenCanvas("GameplayCanvas");
            var flow = canvas.gameObject.AddComponent<UIFlowController>();
            var hud = canvas.gameObject.AddComponent<HUDController>();
            flow.hud = hud;

            // Moody Radial Shadow Vignette + Dynamic Danger Vignette
            GameObject mvGo = new GameObject("MoodVignette");
            mvGo.transform.SetParent(canvas.transform, false);
            var mvrt = mvGo.AddComponent<RectTransform>();
            mvrt.anchorMin = Vector2.zero; mvrt.anchorMax = Vector2.one;
            mvrt.offsetMin = Vector2.zero; mvrt.offsetMax = Vector2.zero;
            var mvImg = mvGo.AddComponent<Image>();
            mvImg.sprite = LoadSprite("vignette_radial.png");
            mvImg.color = new Color(0.025f, 0.018f, 0.035f, 0.60f);
            mvImg.raycastTarget = false;
            hud.moodVignette = mvImg;

            GameObject vigGo = new GameObject("DangerVignette");
            vigGo.transform.SetParent(canvas.transform, false);
            var vrt = vigGo.AddComponent<RectTransform>();
            vrt.anchorMin = Vector2.zero; vrt.anchorMax = Vector2.one;
            vrt.offsetMin = Vector2.zero; vrt.offsetMax = Vector2.zero;
            var vigImg = vigGo.AddComponent<Image>();
            vigImg.sprite = LoadSprite("vignette_radial.png");
            vigImg.color = new Color(1.0f, 0.16f, 0.43f, 0f);
            vigImg.raycastTarget = false;
            hud.dangerVignette = vigImg;

            // Top-Left Minimalist Floating Telemetry (Borderless Gradient Strip — NOT a chunky corner box!)
            GameObject tlScrim = new GameObject("StatusScrim");
            tlScrim.transform.SetParent(canvas.transform, false);
            var tlrt = tlScrim.AddComponent<RectTransform>();
            tlrt.anchorMin = new Vector2(0f, 1f); tlrt.anchorMax = new Vector2(0f, 1f);
            tlrt.anchoredPosition = new Vector2(210f, -108f); tlrt.sizeDelta = new Vector2(390f, 185f);
            var tlImg = tlScrim.AddComponent<Image>();
            tlImg.sprite = LoadSprite("ui_gradient_left.png");
            tlImg.color = new Color(0.04f, 0.03f, 0.055f, 0.90f);
            tlImg.raycastTarget = false;

            hud.healthSegments = CreateSegmentedBar(tlrt, "SUIT INTEGRITY", 10, ColCyan, -18f, font, out Text hpTxt);
            hud.healthText = hpTxt;
            hud.batterySegments = CreateSegmentedBar(tlrt, "DECK BATTERY", 5, ColAmber, -62f, font, out Text batTxt);
            hud.batteryText = batTxt;
            var (infFill, infTxt) = CreateHudBar(tlrt, "SPORE INFECTION", ColCoral, -106f, font);
            hud.infectionFill = infFill; hud.infectionText = infTxt;

            hud.dashLabel = CreateText(tlrt, "DashLabel", "[SHIFT] THRUST DASH READY", font, 12, ColMint, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(18f, 22f), new Vector2(-36f, 16f), FontStyle.Bold);
            GameObject dTrack = new GameObject("DashTrack");
            dTrack.transform.SetParent(tlrt, false);
            var dtrt = dTrack.AddComponent<RectTransform>();
            dtrt.anchorMin = new Vector2(0f, 0f); dtrt.anchorMax = new Vector2(1f, 0f);
            dtrt.anchoredPosition = new Vector2(0f, 11f); dtrt.sizeDelta = new Vector2(-36f, 5f);
            var dtb = dTrack.AddComponent<Image>(); dtb.sprite = LoadSprite("ui_white.png"); dtb.color = ColBgDark;
            GameObject dFill = new GameObject("DashFill");
            dFill.transform.SetParent(dTrack.transform, false);
            var dfrt = dFill.AddComponent<RectTransform>();
            dfrt.anchorMin = Vector2.zero; dfrt.anchorMax = Vector2.one; dfrt.offsetMin = Vector2.zero; dfrt.offsetMax = Vector2.zero;
            var dfImg = dFill.AddComponent<Image>(); dfImg.sprite = LoadSprite("ui_white.png"); dfImg.type = Image.Type.Filled; dfImg.fillMethod = Image.FillMethod.Horizontal; dfImg.color = ColMint;
            hud.dashFill = dfImg;

            // Top-Center Compact Sector Pill
            RectTransform secPanel = CreatePanel(canvas.transform, "SectionPill", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -34f), new Vector2(560f, 40f), ColPanel);
            hud.sectionText = CreateText(secPanel, "SecTitle", "SEC-01  ·  AIRLOCK", font, 14, ColTextMain, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(0.62f, 1f), new Vector2(18f, 0f), new Vector2(-10f, 0f), FontStyle.Bold);
            hud.logsText = CreateText(secPanel, "LogsTxt", "LOGS 0/6", font, 13, ColAmber, TextAnchor.MiddleCenter,
                new Vector2(0.62f, 0f), new Vector2(0.82f, 1f), Vector2.zero, Vector2.zero, FontStyle.Bold);
            hud.timerText = CreateText(secPanel, "TimerTxt", "00:00", font, 13, ColCyan, TextAnchor.MiddleRight,
                new Vector2(0.82f, 0f), new Vector2(1f, 1f), new Vector2(-18f, 0f), new Vector2(-10f, 0f), FontStyle.Bold);

            // Bottom-Left Borderless Active Overrides Strip
            GameObject allyStrip = new GameObject("AllyStrip");
            allyStrip.transform.SetParent(canvas.transform, false);
            var asrt = allyStrip.AddComponent<RectTransform>();
            asrt.anchorMin = new Vector2(0f, 0f); asrt.anchorMax = new Vector2(0f, 0f);
            asrt.anchoredPosition = new Vector2(180f, 68f); asrt.sizeDelta = new Vector2(320f, 92f);
            var asImg = allyStrip.AddComponent<Image>();
            asImg.sprite = LoadSprite("ui_gradient_left.png");
            asImg.color = new Color(0.04f, 0.03f, 0.055f, 0.80f);
            asImg.raycastTarget = false;
            hud.allyTimersText = CreateText(asrt, "AllyTxt", "ACTIVE OVERRIDES: NONE", font, 14, ColMint, TextAnchor.UpperLeft,
                Vector2.zero, Vector2.one, new Vector2(8f, 0f), new Vector2(-24f, -18f), FontStyle.Bold);

            // Top-Center Toast & Reactor Shutdown Bar
            RectTransform toastGo = CreatePanel(canvas.transform, "ToastPanel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -84f), new Vector2(720f, 40f), ColBgDark);
            hud.toastPanel = toastGo.gameObject;
            hud.toastText = CreateText(toastGo, "ToastTxt", "", font, 15, ColTextMain, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-24f, 0f), FontStyle.Bold);

            RectTransform reactorRoot = CreatePanel(canvas.transform, "ReactorProgressPanel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -138f), new Vector2(480f, 54f), ColPanel);
            hud.reactorBarRoot = reactorRoot.gameObject;
            hud.reactorLabelText = CreateText(reactorRoot, "ReactorLbl", "CORE SHUTDOWN 0%", font, 14, ColMint, TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -19f), new Vector2(-20f, 20f), FontStyle.Bold);
            GameObject rTrack = new GameObject("ReactorTrack");
            rTrack.transform.SetParent(reactorRoot, false);
            var rtrt = rTrack.AddComponent<RectTransform>();
            rtrt.anchorMin = new Vector2(0f, 0f); rtrt.anchorMax = new Vector2(1f, 0f);
            rtrt.anchoredPosition = new Vector2(0f, 14f); rtrt.sizeDelta = new Vector2(-28f, 10f);
            var rtb = rTrack.AddComponent<Image>(); rtb.sprite = LoadSprite("ui_white.png"); rtb.color = ColBgDark;
            GameObject rFill = new GameObject("ReactorFill");
            rFill.transform.SetParent(rTrack.transform, false);
            var rfrt = rFill.AddComponent<RectTransform>();
            rfrt.anchorMin = Vector2.zero; rfrt.anchorMax = Vector2.one; rfrt.offsetMin = Vector2.zero; rfrt.offsetMax = Vector2.zero;
            var rfImg = rFill.AddComponent<Image>(); rfImg.sprite = LoadSprite("ui_white.png"); rfImg.type = Image.Type.Filled; rfImg.fillMethod = Image.FillMethod.Horizontal; rfImg.color = ColMint;
            hud.reactorBarFill = rfImg;

            // Bottom-Center Target Scan Tooltip (visible when hovering hackable machine)
            RectTransform targRoot = CreatePanel(canvas.transform, "TargetInfoPanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 62f), new Vector2(440f, 58f), new Color(0.06f, 0.085f, 0.115f, 0.92f));
            hud.targetInfoRoot = targRoot.gameObject;
            hud.targetNameText = CreateText(targRoot, "TargName", "TARGET: SENTRY TURRET", font, 14, ColCyan, TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -18f), new Vector2(-20f, 20f), FontStyle.Bold);
            hud.targetCostText = CreateText(targRoot, "TargCost", "-22% BAT | +15% INF | 30s ALLY", font, 13, ColTextMuted, TextAnchor.MiddleCenter,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 16f), new Vector2(-20f, 18f), FontStyle.Bold);

            // Bottom-Center Hack Channel Progress
            RectTransform chanRoot = CreatePanel(canvas.transform, "ChannelPanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 62f), new Vector2(400f, 58f), ColPanel);
            hud.channelBarRoot = chanRoot.gameObject;
            hud.channelLabelText = CreateText(chanRoot, "ChanLbl", "OVERRIDING...", font, 14, ColMint, TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -18f), new Vector2(-20f, 20f), FontStyle.Bold);
            GameObject cTrack = new GameObject("ChanTrack");
            cTrack.transform.SetParent(chanRoot, false);
            var ctrt = cTrack.AddComponent<RectTransform>();
            ctrt.anchorMin = new Vector2(0f, 0f); ctrt.anchorMax = new Vector2(1f, 0f);
            ctrt.anchoredPosition = new Vector2(0f, 15f); ctrt.sizeDelta = new Vector2(-28f, 10f);
            var ctb = cTrack.AddComponent<Image>(); ctb.sprite = LoadSprite("ui_white.png"); ctb.color = ColBgDark;
            GameObject cFill = new GameObject("ChanFill");
            cFill.transform.SetParent(cTrack.transform, false);
            var cfrt = cFill.AddComponent<RectTransform>();
            cfrt.anchorMin = Vector2.zero; cfrt.anchorMax = Vector2.one; cfrt.offsetMin = Vector2.zero; cfrt.offsetMax = Vector2.zero;
            var cfImg = cFill.AddComponent<Image>(); cfImg.sprite = LoadSprite("ui_white.png"); cfImg.type = Image.Type.Filled; cfImg.fillMethod = Image.FillMethod.Horizontal; cfImg.color = ColMint;
            hud.channelBarFill = cfImg;

            // Bottom-Right Data Log Card
            RectTransform logCard = CreatePanel(canvas.transform, "LogCardPanel", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-245f, 96f), new Vector2(440f, 148f), ColPanel);
            hud.logCardPanel = logCard.gameObject;
            hud.logTitleText = CreateText(logCard, "LogTitle", "DATA LOG", font, 15, ColAmber, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(18f, -24f), new Vector2(-60f, 24f), FontStyle.Bold);
            hud.logBodyText = CreateText(logCard, "LogBody", "", font, 14, ColTextMain, TextAnchor.UpperLeft,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, -14f), new Vector2(-36f, -46f));
            Button logDismiss = CreateButton(logCard, "BtnDismissLog", "X", font, 13,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -22f), new Vector2(30f, 26f), ColAmber);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(logDismiss.onClick, hud.DismissLogCard);

            // Tactical Crosshair Cursor
            GameObject chGo = new GameObject("Crosshair");
            chGo.transform.SetParent(canvas.transform, false);
            var chRt = chGo.AddComponent<RectTransform>();
            chRt.sizeDelta = new Vector2(36f, 36f);
            var chImg = chGo.AddComponent<Image>();
            chImg.sprite = LoadSprite("crosshair.png");
            chImg.color = new Color(0.85f, 0.92f, 0.98f, 0.72f);
            chImg.raycastTarget = false;
            hud.crosshairRect = chRt;
            hud.crosshairImage = chImg;

            // Pause Overlay
            RectTransform pauseOverlay = CreatePanel(canvas.transform, "PausePanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(420f, 320f), ColBgDark);
            flow.pausePanel = pauseOverlay.gameObject;
            CreateText(pauseOverlay, "PauseTitle", "SYSTEM PAUSED", font, 26, ColTextMain, TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -44f), new Vector2(0f, 38f), FontStyle.Bold);

            Button bRes = CreateButton(pauseOverlay, "BtnResume", "RESUME", font, 18,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 35f), new Vector2(310f, 48f), ColMint);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(bRes.onClick, flow.OnResumeClicked);

            Button bRet = CreateButton(pauseOverlay, "BtnRestart", "RESTART SECTION", font, 18,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -25f), new Vector2(310f, 48f), ColAmber);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(bRet.onClick, flow.OnRestartRoomClicked);

            Button bMenu = CreateButton(pauseOverlay, "BtnMainMenu", "MAIN MENU", font, 18,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -85f), new Vector2(310f, 48f), ColCoral);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(bMenu.onClick, flow.OnQuitToMenuClicked);
            pauseOverlay.gameObject.SetActive(false);

            // Result Panel (Victory / GameOver)
            RectTransform resOverlay = CreatePanel(canvas.transform, "ResultPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(580f, 440f), ColBgDark);
            var rp = resOverlay.gameObject.AddComponent<ResultPanel>();
            flow.resultPanel = rp;

            rp.headerText = CreateText(resOverlay, "ResHeader", "SIGNAL LOST", font, 32, ColCoral, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(32f, -46f), new Vector2(-140f, 42f), FontStyle.Bold);
            rp.subheaderText = CreateText(resOverlay, "ResSub", "", font, 15, ColTextMuted, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(32f, -84f), new Vector2(-140f, 36f));

            RectTransform badge = CreatePanel(resOverlay, "RatingBadge", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-68f, -64f), new Vector2(74f, 74f), ColPanel);
            rp.ratingBadgeText = CreateText(badge, "RatingTxt", "S", font, 38, ColMint, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, FontStyle.Bold);

            rp.statsText = CreateText(resOverlay, "ResStats", "", font, 19, ColTextMain, TextAnchor.UpperLeft,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -15f), new Vector2(500f, 180f));

            Button rRetry = CreateButton(resOverlay, "BtnRetry", "RETRY SECTION", font, 18,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-130f, 48f), new Vector2(235f, 50f), ColMint);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(rRetry.onClick, rp.OnRetryClicked);

            Button rMenu = CreateButton(resOverlay, "BtnMenu", "MAIN MENU", font, 18,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(130f, 48f), new Vector2(235f, 50f), ColCyan);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(rMenu.onClick, rp.OnMainMenuClicked);

            rp.retryButton = rRetry;
            rp.mainMenuButton = rMenu;
            resOverlay.gameObject.SetActive(false);
        }
    }
}
