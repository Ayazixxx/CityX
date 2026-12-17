using System.Collections.Generic;
using System.IO;
using CityX.Character;
using CityX.View;
using CityX.World;
using FishNet.Object;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CityX.ViewEditor
{
    /// <summary>
    /// Builds the massing scene from scratch, including its materials.
    ///
    /// WHY THIS IS A SCRIPT AND NOT A HAND-AUTHORED SCENE. A .unity file is a
    /// large opaque YAML blob that cannot be reviewed in a diff and cannot be
    /// regenerated if it breaks. Everything here is a dozen lines of readable
    /// setup instead, and re-running it repairs the scene rather than requiring
    /// somebody to remember what was in it.
    ///
    /// Runs headlessly:
    ///   Unity.exe -batchmode -quit -projectPath &lt;proj&gt;
    ///             -executeMethod CityX.ViewEditor.CityMassingSceneBuilder.Build
    /// </summary>
    public static class CityMassingSceneBuilder
    {
        /// <summary>The brightest a pixel counts as to the bloom, in multiples of white (see where the bloom is set up).</summary>
        public const float BloomClamp = 10.0f;

        private const string SceneDirectory = "Assets/CityX/Scenes";
        private const string ScenePath = SceneDirectory + "/CityMassing.unity";
        private const string MaterialDirectory = "Assets/CityX/View/Materials";

        /// <summary>
        /// The real, played game world's own seed. Requested: "generate
        /// a new world every time you make a change to the city
        /// generation" -- was two separate hardcoded 54145500 literals
        /// (TerrainField and CityStreamer.WorldSeed below) that had to be
        /// kept in sync by hand; a single named constant here is what
        /// actually makes rerolling it, going forward, a one-line, can't-
        /// miss-a-spot change. TitleScreenBuilder/CityMassingCapture/
        /// GrapplingHookBuilder each still carry their OWN copy of this
        /// same number (different files, no shared constant to reference
        /// across assemblies) -- change all of them together, or the title
        /// screen's backdrop and the massing scene's own city stop
        /// matching.
        /// </summary>
        private const int WorldSeed = CitySeed.Default;

        /// <summary>How glossy the city's three shared surfaces are when DRY. The rain restores to exactly these.</summary>
        private const float GroundDrySmoothness = 0.10f;
        private const float PavementDrySmoothness = 0.05f;
        private const float ConcreteDrySmoothness = 0.04f;

        /// <summary>One of the plastic cutlery's prefabs (whole or snapped) as the bag's list has it.</summary>
        private static CityX.Character.Inventory.ItemPrefabEntry PlasticCutlery(string itemId) =>
            new CityX.Character.Inventory.ItemPrefabEntry { ItemId = itemId, Prefab = CityX.WeaponsEditor.PlasticCutleryBuilder.Prefab(itemId) };

        [MenuItem("CityX/Rebuild Massing Scene")]
        public static void Build()
        {
            Directory.CreateDirectory(SceneDirectory);
            Directory.CreateDirectory(MaterialDirectory);

            CityFacadeTextures.Build();
            HazeSetup.EnsureFeature();   // the city's air: a full-screen height-fog pass (Shaders/CityXHaze.shader), driven by DayNightCycle
            OutlineSetup.EnsureFeature();   // the cel look's black lines: a full-screen edge pass (Shaders/CityXOutline.shader, CelShading)
            LightShaftsSetup.EnsureFeature();   // sunbeams and tower shadows in the air: a full-screen pass after the haze (Shaders/CityXLightShafts.shader, docs/LIGHTING.md)
            SeenThroughWallsSetup.EnsureFeature();   // whom a cyclops sees through walls, outlined in red (Shaders/CityXSeenThroughWalls.shader, docs/SPECIES.md)
            WetMirrorSetup.EnsureFeature();   // what the wet streets mirror in the rain: the last frame's picture, kept (Shaders/CityXWetMirror.hlsl, docs/WET_STREETS.md)

            // The mesh builder writes UVs in METRES, so tiling is simply the
            // reciprocal of how many metres of world each texture covers. That
            // is what makes the facade line up with real floors and window
            // columns on every face of every building with no per-building UV
            // work -- and it is why these numbers are derived from the texture
            // rather than typed in.
            Material ground = EnsureMaterial("CityGround", "CityRoad", 8.0f, GroundDrySmoothness);
            // Also carries roofs and walkway decks -- same material in the real
            // world, and the buffer is named flatConcrete for that reason.
            Material pavement = EnsureMaterial("CityPavement", "CityPavement", 4.0f, PavementDrySmoothness);
            // The walls (and, since a building is one draw, its roof and trim) use the facade shader: eight wall materials in a texture
            // array, picked per building by the look stamped on its vertices. Still named CityConcrete so everything that finds it by
            // name keeps working.
            FacadeTextureBuilder.Build(false);
            Material structure = FacadeTextureBuilder.EnsureMaterial();
            Material darkGlass = EnsureGlassMaterial("CityGlassDark", false);
            Material litGlass = EnsureGlassMaterial("CityGlassLit", true);
            Material crackedGlass = EnsureGlassMaterial("CityGlassCracked", false, cracked: true);
            Material crackDecal = EnsureCrackDecalMaterial();
            Material houseGlass = OldGuysHouseMaterials.EnsureGlass();
            GameObject shards = GlassShardsBuilder.Build();

            // building_door.gd's own DOOR_COLOR / HANDLE_COLOR. Lit, unlike the
            // lane paint -- a door is a real object catching real light, and an
            // unshaded one would read as a sticker on the wall.
            Material door = EnsureLitMaterial("BuildingDoor", new Color(0.42f, 0.28f, 0.16f));
            Material doorHandle = EnsureLitMaterial("BuildingDoorHandle",
                new Color(0.72f, 0.68f, 0.55f));

            // city_chunk.gd's own LINE_COLOR_YELLOW / LINE_COLOR_WHITE.
            Material roadLine = EnsureMarkingMaterial("RoadLine", new Color(0.95f, 0.75f, 0.10f));
            Material crosswalk = EnsureMarkingMaterial("Crosswalk", new Color(0.92f, 0.92f, 0.90f));

            // A cool dark steel, deliberately distinct from both the door
            // handle's warm brass and the pavement's own light concrete --
            // a guardrail has to read as a different material at a glance,
            // not just a different shape.
            Material guardRail = EnsureLitMaterial("CityGuardRail", new Color(0.28f, 0.30f, 0.33f));

            // Warm wood, the same "park furniture" brown a real bench slat
            // is painted or stained -- distinct from the guardrail's cool
            // steel and the pavement's light concrete for the same reason.
            Material benchWood = EnsureLitMaterial("CityBenchWood", new Color(0.42f, 0.28f, 0.16f));
            // Darker, aged wood -- a reading stand reads as furniture in
            // its own right, distinct from a bench's own lighter warm brown.
            Material bookStand = EnsureLitMaterial("CityBookStand", new Color(0.24f, 0.16f, 0.10f));

            // Park lawns and tree canopies -- a flat, slightly cool green that
            // sits between the concrete grey and the night sky without
            // fighting either. Trunks reuse the bench wood.
            Material grass = EnsureLitMaterial("CityGrass", new Color(0.17f, 0.33f, 0.14f));

            Material skyDome = EnsureSkyMaterial();
            VolumeProfile grade = EnsureGradeProfile();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // An empty scene has no environment lighting, so every surface
            // facing away from the sun goes almost black -- and in a city of
            // narrow canyons that is most surfaces. DayNightCycle overwrites
            // this every frame; it is set here so the scene still looks right
            // when opened without pressing play.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = SkyCycle.At(SkyCycle.StartSeconds).AmbientColour;

            // THE SKY IS ALSO WHAT THE CITY REFLECTS. Godot's environment sets
            // reflected_light_source to the sky, and until this scene had a sky
            // at all there was nothing for a window to reflect -- which is a
            // large part of why glass at 0.86 smoothness still read as flat
            // dark paint rather than as glass.
            RenderSettings.skybox = skyDome;
            RenderSettings.defaultReflectionMode =
                UnityEngine.Rendering.DefaultReflectionMode.Skybox;

            // --- light. A sun and a moon on one arc, driven by DayNightCycle.
            // --- Their angle, colour, intensity and which of them casts a
            // --- shadow are all decided by SkyCycle, so nothing about the
            // --- lighting is set here beyond what kind of lights they are.
            GameObject sunObject = new GameObject("Sun");
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;

            // Screen-space lens flare -- the RP asset already has
            // m_SupportScreenSpaceLensFlare on, but nothing was ever
            // attached to make use of it. useOcclusion matters more here
            // than it would in an open scene: this is a dense city of
            // narrow canyons, so most of the time the sun is behind a
            // building, and without occlusion the flare would shine
            // straight through it.
            LensFlareComponentSRP sunFlare = sunObject.AddComponent<LensFlareComponentSRP>();
            sunFlare.lensFlareData = EnsureSunLensFlareData();
            sunFlare.intensity = 1.4f;
            sunFlare.useOcclusion = true;
            sunFlare.occlusionRadius = 0.2f;
            sunFlare.sampleCount = 16;

            GameObject moonObject = new GameObject("Moon");
            Light moon = moonObject.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.shadows = LightShadows.Soft;

            // --- camera, standing in a street rather than above the city, since
            // --- street level is where the reference lives.
            GameObject cameraObject = new GameObject("FlyCamera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.farClipPlane = 3000.0f;   // past the skyline tier's reach (SkylineStreamer.RadiusMetres, 2200 m; was 2000 before 2026-10-15)
            camera.nearClipPlane = 0.15f;
            // player.gd's own camera.fov -- ThirdPersonCamera.Awake reads
            // _restFieldOfView straight off this Camera component (the same
            // "captured from whatever's already configured" idiom player.gd's
            // own _default_fov uses), so it has to be set explicitly here or
            // it silently falls back to Unity's own unrelated default (60,
            // narrower than Godot's real 75 -- never noticed because nothing
            // ever set it either way). Requested: "I WANT IT EXACTLY THE
            // SAME," found by actually reading player.gd instead of guessing.
            camera.fieldOfView = ThirdPersonCamera.DefaultFieldOfView;
            camera.backgroundColor = new Color(0.55f, 0.60f, 0.66f);
            camera.allowHDR = true;
            camera.allowMSAA = true;
            // MSAA alone (the URP asset's own m_MSAA) only smooths true
            // geometric edges. This city's window/rib/facade detail is a lot
            // of small hard-edged geometry viewed at street level, and the
            // difference an added SMAA pass makes there is exactly what
            // reads as "pixelated" without it -- so both run together
            // rather than relying on MSAA alone.
            UniversalAdditionalCameraData cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraData.antialiasingQuality = AntialiasingQuality.High;
            // Bug, the camera-side twin of the Volume persistence bug
            // documented on EnsureGradeProfile: UniversalAdditionalCameraData's
            // own renderPostProcessing defaults to FALSE, and nothing here ever
            // set it true. The grade Volume below has been correctly wired and
            // correctly persisted since that earlier fix, but this camera was
            // never actually asking to use it -- so tonemapping, bloom,
            // vignette, chromatic aberration and film grain have never actually
            // rendered in the real game at all. Confirmed directly against the
            // committed scene file: m_RenderPostProcessing serialized as 0 on
            // both cameras in CityMassing.unity.
            cameraData.renderPostProcessing = true;
            // A pixel that is not a number goes into the bloom as the brightest thing there can be and comes out a glowing dot, flickering as
            // the view moves (owner, 2026-11-08, on gore; the torn meat made them, GoreMeshes.Direction). URP's guard draws such a pixel black,
            // whatever made it.
            cameraData.stopNaN = true;
            cameraObject.AddComponent<FlyCamera>();
            cameraObject.AddComponent<AudioListener>();

            // The city's own plan decides where the player starts: the junction nearest the origin, which is downtown.
            CityWorld cityWorld = new CityWorld(WorldSeed);
            cityWorld.Plan.TryFindSpawn(out double spawnX, out double spawnZ);
            float groundHeight = (float)cityWorld.Terrain.ContinuousHeightAt(spawnX, spawnZ);
            // Captured here, not looked up later with FindFirstObjectByType --
            // the scene ends up with SEVERAL Ragdoll components (the sparring
            // dummies are Civilian.prefab-based too, and each carries its
            // own), so a type-only lookup after they all exist is genuinely
            // ambiguous about which one it finds.
            // The bug report this caused: "/sleep" wired to whichever Ragdoll
            // FindFirstObjectByType happened to return first -- some NPC
            // somewhere, never the player -- so typing it visibly did nothing
            // to the character actually being watched.
            Ragdoll playerRagdoll = null;
            // Same reasoning, same fix shape: captured off the player
            // directly rather than looked up by type later, once the
            // watchdog needs GrappleSwing/PlayerLocomotion to log which
            // systems were in play when something looked wrong.
            GrappleSwing playerGrappleSwing = null;
            PlayerLocomotion playerLocomotion = null;
            GameObject playerObjectForWatchdog = null;
            CityX.Character.EnemyNetwork.Kind[] networkedEnemies = System.Array.Empty<CityX.Character.EnemyNetwork.Kind>();
            cameraObject.transform.position = new Vector3(
                (float)spawnX, groundHeight + 1.7f, (float)spawnZ);
            cameraObject.transform.rotation = Quaternion.Euler(4.0f, 35.0f, 0.0f);

            // --- weapons/wearables. Built here, once, so both the player's
            // --- own Inventory.ItemPrefabs and the dev console's /spawn +
            // --- /equip can point at the very same prefabs.
            GameObject bottlePrefab = CityX.WeaponsEditor.BottleBuilder.Build();
            GameObject hoodedCloakPrefab = CityX.WearablesEditor.HoodedCloakBuilder.Build();
            GameObject midnightCoatPrefab = CityX.WearablesEditor.MidnightCoatBuilder.Build();
            GameObject greenParkaPrefab = CityX.WearablesEditor.FurHoodedParkaBuilder.Build();
            GameObject maroonParkaPrefab = CityX.WearablesEditor.FurHoodedParkaBuilder.BuildMaroon();
            GameObject brownCoatPrefab = CityX.WearablesEditor.HoodedCoatBuilder.Build(CityX.WearablesEditor.HoodedCoatBuilder.Brown);
            GameObject blackCoatPrefab = CityX.WearablesEditor.HoodedCoatBuilder.Build(CityX.WearablesEditor.HoodedCoatBuilder.Black);
            GameObject tShirtPrefab = CityX.WearablesEditor.TShirtBuilder.Build();
            GameObject blackJeansPrefab = CityX.WearablesEditor.JeansBuilder.Build();
            GameObject blueJeansPrefab = CityX.WearablesEditor.JeansBuilder.BuildBlue();
            GameObject bredJeansPrefab = CityX.WearablesEditor.JeansBuilder.BuildBred();
            GameObject maroonJeansPrefab = CityX.WearablesEditor.JeansBuilder.BuildMaroon();
            GameObject khakisPrefab = CityX.WearablesEditor.JeansBuilder.BuildKhakis();
            GameObject greyJeansPrefab = CityX.WearablesEditor.JeansBuilder.BuildGrey();
            GameObject whiteSneakerPrefab = CityX.WearablesEditor.WhiteSneakerBuilder.Build();
            GameObject bwSneakersPrefab = CityX.WearablesEditor.WhiteSneakerBuilder.BuildBW();
            GameObject blackSneakersPrefab = CityX.WearablesEditor.WhiteSneakerBuilder.BuildBlack();
            GameObject gbSneakersPrefab = CityX.WearablesEditor.WhiteSneakerBuilder.BuildGB();
            GameObject greySneakersPrefab = CityX.WearablesEditor.WhiteSneakerBuilder.BuildGrey();
            GameObject wornBootsPrefab = CityX.WearablesEditor.WornBootsBuilder.Build();
            GameObject bloodRavenTShirtPrefab = CityX.WearablesEditor.TShirtBuilder.BuildBloodRaven();
            GameObject redCamoTShirtPrefab = CityX.WearablesEditor.TShirtBuilder.BuildRedCamo();
            GameObject blackTShirtPrefab = CityX.WearablesEditor.TShirtBuilder.BuildBlack();
            GameObject cityXShirtPrefab = CityX.WearablesEditor.TShirtBuilder.BuildCityX();
            GameObject redStripedTShirtPrefab = CityX.WearablesEditor.TShirtBuilder.BuildRedStriped();
            GameObject meshShirtPrefab = CityX.WearablesEditor.MeshShirtBuilder.Build();
            GameObject longSleeveTShirtPrefab = CityX.WearablesEditor.TShirtBuilder.BuildLongSleeve();
            GameObject blackLongSleeveTShirtPrefab = CityX.WearablesEditor.TShirtBuilder.BuildBlackLongSleeve();
            GameObject grapplingHookPrefab = CityX.WeaponsEditor.GrapplingHookBuilder.Build();
            GameObject pistolPrefab = CityX.WeaponsEditor.PistolBuilder.Build();
            GameObject jetpackPrefab = CityX.WeaponsEditor.JetpackBuilder.Build();
            GameObject parachutePrefab = CityX.WeaponsEditor.ParachuteBuilder.Build();
            // Angel wings (2026-10-28): drawn in code, a stand-in until the owner's model (docs/WINGS.md).
            GameObject angelWingsPrefab = CityX.WeaponsEditor.AngelWingsBuilder.Build();
            GameObject darkAngelWingsPrefab = CityX.WeaponsEditor.AngelWingsBuilder.BuildDark();
            GameObject batWingsPrefab = CityX.WeaponsEditor.BatWingsBuilder.Build();
            GameObject spikeSwordPrefab = CityX.WeaponsEditor.SpikeSwordBuilder.Build();
            GameObject combatSwordPrefab = CityX.WeaponsEditor.CombatSwordBuilder.Build();
            GameObject metalCrowbarPrefab = CityX.WeaponsEditor.MetalCrowbarBuilder.Build();
            GameObject machetePrefab = CityX.WeaponsEditor.MacheteBuilder.Build();
            GameObject baseballBatPrefab = CityX.WeaponsEditor.BaseballBatBuilder.Build();
            GameObject woodPlankPrefab = CityX.WeaponsEditor.WoodPlankBuilder.Build();
            GameObject sledgehammerPrefab = CityX.WeaponsEditor.SledgehammerBuilder.Build();
            GameObject spearPrefab = CityX.WeaponsEditor.SpearBuilder.Build();
            GameObject boStaffPrefab = CityX.WeaponsEditor.BoStaffBuilder.Build();
            GameObject chainPrefab = CityX.WeaponsEditor.ChainBuilder.Build();
            GameObject kitchenKnifePrefab = CityX.WeaponsEditor.KitchenKnifeBuilder.Build();
            GameObject butterKnifePrefab = CityX.WeaponsEditor.KitchenKnifeBuilder.BuildButterKnife();
            CityX.WeaponsEditor.PlasticCutleryBuilder.BuildAll();   // the fork, the spoon and the knife, whole and snapped
            GameObject flamethrowerPrefab = CityX.WeaponsEditor.FlamethrowerBuilder.Build();
            GameObject ak47Prefab = CityX.WeaponsEditor.AK47Builder.Build();
            GameObject shotgunPrefab = CityX.WeaponsEditor.ShotgunBuilder.Build();
            GameObject rpgPrefab = CityX.WeaponsEditor.RPGBuilder.Build();
            GameObject laserPistolPrefab = CityX.WeaponsEditor.LaserGunBuilder.BuildPistol();
            GameObject laserRiflePrefab = CityX.WeaponsEditor.LaserGunBuilder.BuildRifle();
            // Ammunition for each gun (2026-11-21): boxes on the ground, rounds in the bag, loaded by R (AmmoBuilder; the rockets copy the RPG's).
            GameObject pistolAmmoPrefab = CityX.WeaponsEditor.AmmoBuilder.BuildPistol();
            GameObject energyCellsPrefab = CityX.WeaponsEditor.AmmoBuilder.BuildEnergyCells();
            GameObject rifleAmmoPrefab = CityX.WeaponsEditor.AmmoBuilder.BuildRifle();
            GameObject shotgunShellsPrefab = CityX.WeaponsEditor.AmmoBuilder.BuildShotgun();
            GameObject rpgRocketsPrefab = CityX.WeaponsEditor.AmmoBuilder.BuildRockets();
            GameObject sprayCanPrefab = CityX.WeaponsEditor.SprayCanBuilder.Build();
            GameObject phizzCanPrefab = CityX.WeaponsEditor.PhizzCanBuilder.Build();
            GameObject oilCanPrefab = CityX.WeaponsEditor.OilCanBuilder.Build();
            GameObject phizzBottlePrefab = CityX.WeaponsEditor.FullBottleBuilder.Build();
            GameObject phizzPlasticBottlePrefab = CityX.WeaponsEditor.PhizzPlasticBottleBuilder.Build(out GameObject plasticBottlePrefab);
            GameObject phizzTwoLitrePrefab = CityX.WeaponsEditor.PhizzTwoLitreBuilder.Build(out GameObject twoLitreBottlePrefab);
            GameObject waterBottlePrefab = CityX.WeaponsEditor.WaterBottleBuilder.Build(out GameObject emptyWaterBottlePrefab);
            GameObject knightHelmetPrefab = CityX.WearablesEditor.KnightHelmetBuilder.Build();
            GameObject farmerHatPrefab = CityX.WearablesEditor.FarmerHatBuilder.Build();
            GameObject plasticBagPrefab = CityX.WearablesEditor.PlasticBagBuilder.Build();
            GameObject clawSkullPrefab = CityX.WearablesEditor.ClawSkullBuilder.Build();
            GameObject squirrelMaskPrefab = CityX.WearablesEditor.SquirrelMaskBuilder.Build();
            GameObject threeDGlassesPrefab = CityX.WearablesEditor.ThreeDGlassesBuilder.Build();
            // The round shield (2026-10-27): drawn in code, a stand-in to test shields with (docs/SHIELD.md).
            GameObject roundShieldPrefab = CityX.WearablesEditor.RoundShieldBuilder.Build();
            GameObject riotShieldPrefab = CityX.WearablesEditor.RiotShieldBuilder.Build();
            // The magic staffs (2026-10-27): drawn in code, stand-ins until the owner's models (docs/STAFFS.md).
            GameObject arcaneStaffPrefab = CityX.WeaponsEditor.StaffBuilder.BuildArcane();
            GameObject fireballStaffPrefab = CityX.WeaponsEditor.StaffBuilder.BuildFireball();
            GameObject iceShardStaffPrefab = CityX.WeaponsEditor.StaffBuilder.BuildIceShard();
            GameObject waterStaffPrefab = CityX.WeaponsEditor.StaffBuilder.BuildWater();
            GameObject lavaStaffPrefab = CityX.WeaponsEditor.StaffBuilder.BuildLava();
            GameObject venomStaffPrefab = CityX.WeaponsEditor.StaffBuilder.BuildVenom();
            // The flame staff (2026-10-28) and its fire, which PlayerAbilityWiring gives the stream's caster by path.
            GameObject flameStaffPrefab = CityX.WeaponsEditor.StaffBuilder.BuildFlame();
            CityX.WeaponsEditor.FlamethrowerBuilder.BuildStaffFlame();
            // The Arcane Beam Staff and the Staff of Healing (2026-10-29): beams drawn in code (docs/STAFFS.md, docs/HEALING.md).
            GameObject arcaneBeamStaffPrefab = CityX.WeaponsEditor.StaffBuilder.BuildArcaneBeam();
            GameObject healingStaffPrefab = CityX.WeaponsEditor.StaffBuilder.BuildHealing();
            // The flashlight (2026-10-29, docs/FLASHLIGHT.md): a torch turned in code; its beam is made at run time.
            GameObject flashlightPrefab = CityX.WeaponsEditor.FlashlightBuilder.Build();
            // The Frost Staff (2026-10-29, docs/FROST.md) and the frag grenade with its in-flight twin (docs/GRENADE.md).
            GameObject frostStaffPrefab = CityX.WeaponsEditor.StaffBuilder.BuildFrost();
            // The Magic Wand and the Magic Staff (2026-10-30, docs/MAGIC_WAND.md): drawn in code, stand-ins until the owner's models.
            GameObject magicWandPrefab = CityX.WeaponsEditor.MagicWandBuilder.Build();
            GameObject magicStaffPrefab = CityX.WeaponsEditor.StaffBuilder.BuildMagic();
            // The Wraith Staff (2026-11-08, docs/WRAITH_STAFF.md): the owner's Meshy model; a wild Wraith's rare drop, it summons one to your side.
            GameObject wraithStaffPrefab = CityX.WeaponsEditor.WraithStaffBuilder.Build();
            GameObject grenadePrefab = CityX.WeaponsEditor.GrenadeBuilder.Build();
            // Semtex (2026-11-11): the grenade that sticks where it lands.
            GameObject semtexPrefab = CityX.WeaponsEditor.GrenadeBuilder.BuildSemtex();
            // The Wooden Boomerang (2026-11-05, docs/BOOMERANG.md), whose in-flight twin PlayerAbilityWiring gives the body by path.
            GameObject boomerangPrefab = CityX.WeaponsEditor.BoomerangBuilder.Build();
            // The Giant Boomerang (2026-11-12): carried on the back, drawn into an aim or thrown straight off it.
            GameObject giantBoomerangPrefab = CityX.WeaponsEditor.BoomerangBuilder.BuildGiant();
            // The Iron Spiked Giant Boomerang (2026-11-19): the owner's Meshy model, carried and thrown as the Giant Boomerang is.
            GameObject ironSpikedBoomerangPrefab = CityX.WeaponsEditor.BoomerangBuilder.BuildIronSpiked();
            // The bow, its arrow (which PlayerAbilityWiring gives the body by path) and the crossbow (2026-10-28, docs/ARCHERY.md).
            GameObject arrowPrefab = CityX.WeaponsEditor.ArcheryBuilder.BuildArrow();
            GameObject bowPrefab = CityX.WeaponsEditor.ArcheryBuilder.BuildBow(arrowPrefab);
            GameObject crossbowPrefab = CityX.WeaponsEditor.ArcheryBuilder.BuildCrossbow(CityX.WeaponsEditor.ArcheryBuilder.BuildBolt());
            // The slingshot and its pebble (2026-10-30, docs/SLINGSHOT.md), which PlayerAbilityWiring gives the body by path.
            GameObject slingshotPrefab = CityX.WeaponsEditor.ArcheryBuilder.BuildSlingshot(CityX.WeaponsEditor.ArcheryBuilder.BuildPebble());
            // The jerry can (2026-10-28, docs/FIRE.md): drawn in code, a stand-in until the owner's model; and the fire's own shader's materials.
            GameObject gasCanPrefab = CityX.WeaponsEditor.JerryCanBuilder.Build();
            CityX.CharacterEditor.FireMaterialsBuilder.Build();
            CityX.CharacterEditor.CamouflageMaterialBuilder.Build();
            // Glacier Spikes' ice (2026-11-12, docs/GLACIER_SPIKES.md): its shader's material, so a build keeps the shader.
            CityX.CharacterEditor.IceMaterialBuilder.Build();
            GameObject mustangPrefab = CityX.VehiclesEditor.CarBuilder.Build();

            // --- the player. The flycam stays on the same object but disabled,
            // --- so switching between walking the city and flying over it is a
            // --- checkbox rather than a scene edit.
            GameObject playerPrefab = CityX.CharacterEditor.PlayerRigBuilder.Build();

            // --- the flying NPC. Run after the player rig (whose animator
            // --- controller asset it shares) and after the jetpack built
            // --- just above (whose prefab it wears, permanently equipped).
            // --- Not placed in the scene here -- like Civilian.prefab, it
            // --- is only ever spawned deliberately, via /spawn flyer.
            CityX.CharacterEditor.FlyingNpcBuilder.Build(jetpackPrefab);

            // --- the Crimson Claw monster. Not placed in the scene here --
            // --- like Civilian.prefab/FlyingNpc.prefab, only ever spawned
            // --- deliberately, via /spawn crimsonclaw.
            CityX.CharacterEditor.CrimsonClawBuilder.Build();

            // --- the Shoota (2026-10-15): the player's own body, white, with the AK-47 and a mind of its own. After the player rig and the AK-47,
            // --- which it is made of; spawned only by /spawn shoota.
            CityX.WeaponsEditor.ShootaBuilder.Build();

            // --- the swordsman (2026-10-17): the player's own body, slate blue, with the combat sword and a duelist's mind. After the player rig
            // --- and the combat sword; spawned only by /spawn swordsman.
            CityX.WeaponsEditor.SwordsmanBuilder.Build();
            // --- Crazy Guy (2026-11-16): the swordsman's make in the owner's guycrazy, with the kitchen knife; /spawn crazyguy.
            WearTheLooksHair(CityX.WeaponsEditor.CrazyGuyBuilder.Build(), CityX.WeaponsEditor.CrazyGuyBuilder.LookPath);
            // --- Squirrel Boy (2026-11-25, docs/SQUIRREL_BOY.md): the owner's squirrel boy in his outfit, fists, up a wall when hurt; /spawn
            // --- squirrelboy.
            WearTheLooksHair(CityX.WeaponsEditor.SquirrelBoyBuilder.Build(), CityX.WeaponsEditor.SquirrelBoyBuilder.LookPath);
            // --- the hobos (2026-11-24, docs/HOBO.md): the owner's two hobo characters, each with each of the four weapons; /spawn hobo, and
            // --- in the streets (MobSpawner).
            GameObject[] hoboPrefabs = CityX.WeaponsEditor.HoboBuilder.BuildAll();
            for (int i = 0; i < hoboPrefabs.Length; i++)
            {
                WearTheLooksHair(hoboPrefabs[i], CityX.WeaponsEditor.HoboBuilder.LookPaths[i / CityX.Character.HoboKinds.Weapons.Length]);
            }

            // --- the Plastivores (2026-12-09, docs/PLASTIVORES.md): the civilized one and the feral one; /spawn plastivore, /spawn feral,
            // --- and in the streets (MobSpawner).
            GameObject[] plastivorePrefabs = CityX.WeaponsEditor.PlastivoreBuilder.BuildAll();
            foreach (GameObject plastivore in plastivorePrefabs)
            {
                // The owner's own Plastivore has hair (2026-12-11; the stand-in look it replaced had none).
                WearTheLooksHair(plastivore, CityX.CharacterEditor.PlastivoreLookBuilder.LookPath);
            }

            // --- the giant (2026-10-29): the player's own body at the Grow spell's size, stone grey, that leaps and slams the ground. After the
            // --- player rig; spawned only by /spawn giant.
            CityX.WeaponsEditor.GiantBuilder.Build();

            // --- the Wraith (2026-10-26): a ghost made of the player's body from the hips up, trailing off into smoke. After the player rig,
            // --- whose body and skull it is cut from; spawned only by /spawn wraith.
            CityX.CharacterEditor.WraithBuilder.Build();
            if (playerPrefab != null)
            {
                GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
                player.name = "Player";
                // The player wears the hairstyle their character chose (CharacterIdentity
                // applies it). Until now only the creator and the character list did -- in
                // the world the hair simply was not there.
                CityX.UIEditor.HairAssets.AddTo(player);
                // A little above the road so the controller settles onto it rather than starting intersecting it.
                player.transform.position = new Vector3((float)spawnX, groundHeight + 0.5f, (float)spawnZ);
                playerRagdoll = player.GetComponent<Ragdoll>();
                playerLocomotion = player.GetComponent<PlayerLocomotion>();
                playerObjectForWatchdog = player;

                cameraObject.GetComponent<FlyCamera>().enabled = false;
                var follow = cameraObject.AddComponent<ThirdPersonCamera>();
                follow.Target = player.transform;
                follow.Ragdoll = playerRagdoll;

                CityX.UIEditor.PlayerHudBuilder.AddToScene(player.GetComponent<PlayerVitals>());

                // Rain hangs off the PLAYER, not the camera -- see RainEffect
                // for why. It starts off; /weather turns it on.
                var rainObject = new GameObject("Rain");
                rainObject.transform.SetParent(player.transform, false);
                RainEffect rain = rainObject.AddComponent<RainEffect>();
                rain.RainSound = AssetDatabase.LoadAssetAtPath<AudioClip>(RainEffect.OutdoorRainSoundPath);
                rain.ThunderRecordings = new[]
                {
                    AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/CityX/UI/Audio/thunder_loud.ogg"),
                    AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/CityX/UI/Audio/thunder_strike.ogg"),
                    AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/CityX/UI/Audio/thunder_clap.ogg"),
                };
                rain.DropMaterial = EnsureRainMaterial();
                rain.SplashMaterial = EnsureSplashMaterial();
                rain.RippleMaterial = EnsureRippleMaterial();

                // The water (docs/WATER.md): the splashes round every body in it, and the materials whatever makes water at run time draws
                // it with (/water; spells later).
                var waterObject = new GameObject("Water");
                var water = waterObject.AddComponent<WaterSplashes>();
                water.WaterMaterial = EnsureWaterMaterial();
                water.RingMaterial = rain.RippleMaterial;
                water.DropMaterial = rain.SplashMaterial;
                // The sewers' water (docs/SEWERS.md): poured by the plan into every tunnel and room, drawn round the camera.
                waterObject.AddComponent<SewerWaterSurface>().Material = EnsureSewerWaterMaterial();

                // NO AMBIENT CROWD. There was one -- a pooled dozen recycled
                // around the viewer as they walked -- and it went at the user's
                // request, matching the Godot build, which retired its own
                // civilian_population.gd to archive/civilian_population/ for
                // the same reason. Nothing places a pedestrian automatically
                // now; Civilian is still built and still placed deliberately by
                // the scale screenshots.
                //
                // NO SPARRING DUMMIES AT SPAWN EITHER -- Requested: "get
                // rid of these objects from spawn." Still fully available on
                // demand via the real console (`/spawn dummy`, see
                // DevConsoleView.Spawn's own identical capsule-building
                // case), just not dropped in the player's own path
                // automatically every time the scene builds.

                // --- the banner and the sound when a room becomes the player's (docs/HOMES.md).
                var claim = player.AddComponent<CityX.Character.ClaimSystem>();

                var claimSoundObject = new GameObject("ClaimSound");
                claimSoundObject.transform.SetParent(player.transform, false);
                var claimSource = claimSoundObject.AddComponent<AudioSource>();
                claimSource.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(
                    "Assets/CityX/UI/Audio/building_acquired.mp3");
                claimSource.playOnAwake = false;
                claimSource.spatialBlend = 0.0f;
                claim.AcquiredSoundSource = claimSource;

                // --- the intro cutscene. Only actually starts for a
                // --- genuinely new character (see IntroCutsceneStarter's
                // --- own PlaySession check) -- pressing Play directly on
                // --- this scene, which is how the world is normally worked
                // --- on and tested, never sets PlaySession.Character at all
                // --- and so never triggers it.
                var introStarter = player.AddComponent<CityX.Character.IntroCutsceneStarter>();
                introStarter.Controller = player.GetComponent<CharacterController>();
                introStarter.OrbitCamera = follow;
                introStarter.InputReader = player.GetComponent<PlayerInputReader>();
                introStarter.Animator = player.GetComponentInChildren<Animator>();
                introStarter.CameraTransform = cameraObject.transform;
                introStarter.Locomotion = player.GetComponent<PlayerLocomotion>();
                introStarter.RuinsMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(
                    "Assets/CityX/UI/Audio/ruins1.mp3");
                introStarter.GroundImpactSound = AssetDatabase.LoadAssetAtPath<AudioClip>(
                    "Assets/CityX/UI/Audio/cutscene_ground_impact.mp3");

                // --- Old Guy. Stands a few metres off, facing the spawn
                // --- point -- "he watches you land" is the doc comment
                // --- old_guy.gd itself opens with. NOT instantiated
                // --- directly -- OldGuySpawner defers that until the intro
                // --- cutscene above has actually handed control back for a
                // --- new character, matching main.gd's own
                // --- _spawn_old_guy_when_playable (see that class's own
                // --- doc comment): he must never be standing there, fully
                // --- visible, for the whole of the player's own fall.
                GameObject dialogueBoxPrefab = CityX.UIEditor.DialogueBoxBuilder.Build();
                GameObject oldGuyPrefab = CityX.CharacterEditor.OldGuyBuilder.Build(dialogueBoxPrefab);
                if (oldGuyPrefab != null)
                {
                    Vector3 oldGuySpawnPosition = player.transform.position + new Vector3(3.0f, 0.0f, 3.0f);
                    Vector3 facing = player.transform.position - oldGuySpawnPosition;
                    Quaternion oldGuySpawnRotation = facing.sqrMagnitude > 0.0001f
                        ? Quaternion.LookRotation(new Vector3(facing.x, 0.0f, facing.z), Vector3.up)
                        : Quaternion.identity;

                    var oldGuySpawnerObject = new GameObject("OldGuySpawner");
                    var oldGuySpawner = oldGuySpawnerObject.AddComponent<CityX.Character.OldGuySpawner>();
                    oldGuySpawner.OldGuyPrefab = oldGuyPrefab;
                    oldGuySpawner.SpawnPosition = oldGuySpawnPosition;
                    oldGuySpawner.SpawnRotation = oldGuySpawnRotation;
                    oldGuySpawner.IntroStarter = introStarter;
                }

                var bubbleObject = new GameObject("SpeechBubble");
                bubbleObject.transform.SetParent(player.transform, false);
                var bubble = bubbleObject.AddComponent<CityX.Character.SpeechBubble>();
                bubble.Anchor = player.transform;
                var locomotion = player.GetComponent<PlayerLocomotion>();
                if (locomotion != null)
                {
                    bubble.AnchorHeadHeight = locomotion.StandingHeight;
                }

                // --- grab/carry. Hold E on a Grabbable rigidbody (a limp
                // --- ragdoll bone) to lift it; a tap while carrying drops
                // --- it. Movement/looking stay free -- see GrabCarry's own
                // --- doc comment for why it never touches
                // --- PlayerInputReader/ThirdPersonCamera.enabled.
                //
                // NO DEMO CRATE AT SPAWN -- Requested: "get rid of these
                // objects from spawn." A knocked-out ragdoll already gives
                // Grabbable something real to pick up; the crate was only
                // ever a stand-in for testing this before ragdolls existed.
                var grabCarry = player.AddComponent<CityX.Character.GrabCarry>();
                grabCarry.Vitals = player.GetComponent<PlayerVitals>();
                grabCarry.Eye = cameraObject.transform;

                // --- inventory. /equip and /unequip in the dev console still
                // --- work too -- both go through the same Inventory calls.
                var inventory = player.AddComponent<CityX.Character.Inventory>();
                inventory.ItemPrefabs = new[]
                {
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.GlassBottle, Prefab = bottlePrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.HoodedCloak, Prefab = hoodedCloakPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.MidnightCoat, Prefab = midnightCoatPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.GreenFurHoodedParka, Prefab = greenParkaPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.MaroonFurHoodedParka, Prefab = maroonParkaPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.BrownCoat, Prefab = brownCoatPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.BlackCoat, Prefab = blackCoatPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.TShirt, Prefab = tShirtPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.BlackJeans, Prefab = blackJeansPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.BlueJeans, Prefab = blueJeansPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.BredJeans, Prefab = bredJeansPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.MaroonJeans, Prefab = maroonJeansPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.Khakis, Prefab = khakisPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.GreyJeans, Prefab = greyJeansPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.WhiteSneaker, Prefab = whiteSneakerPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.BWSneakers, Prefab = bwSneakersPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.BlackSneakers, Prefab = blackSneakersPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.GBSneakers, Prefab = gbSneakersPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.GreySneakers, Prefab = greySneakersPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.WornBoots, Prefab = wornBootsPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.BloodRavenTShirt, Prefab = bloodRavenTShirtPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.RedCamoTShirt, Prefab = redCamoTShirtPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.BlackTShirt, Prefab = blackTShirtPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.CityXShirt, Prefab = cityXShirtPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.RedStripedTShirt, Prefab = redStripedTShirtPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.MeshShirt, Prefab = meshShirtPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.LongSleeveTShirt, Prefab = longSleeveTShirtPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.BlackLongSleeveTShirt, Prefab = blackLongSleeveTShirtPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.GrapplingHook, Prefab = grapplingHookPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.Pistol, Prefab = pistolPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.Jetpack, Prefab = jetpackPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.Parachute, Prefab = parachutePrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.AngelWings, Prefab = angelWingsPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.DarkAngelWings, Prefab = darkAngelWingsPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.BatWings, Prefab = batWingsPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.SpikeSword, Prefab = spikeSwordPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.CombatSword, Prefab = combatSwordPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.KitchenKnife, Prefab = kitchenKnifePrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.ButterKnife, Prefab = butterKnifePrefab },
                    PlasticCutlery(CityX.Items.ItemRegistry.PlasticFork), PlasticCutlery(CityX.Items.ItemRegistry.PlasticSpoon),
                    PlasticCutlery(CityX.Items.ItemRegistry.PlasticKnife), PlasticCutlery(CityX.Items.ItemRegistry.BrokenPlasticFork),
                    PlasticCutlery(CityX.Items.ItemRegistry.BrokenPlasticSpoon), PlasticCutlery(CityX.Items.ItemRegistry.BrokenPlasticKnife),
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.MetalCrowbar, Prefab = metalCrowbarPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.Machete, Prefab = machetePrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.BaseballBat, Prefab = baseballBatPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.WoodPlank, Prefab = woodPlankPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.Sledgehammer, Prefab = sledgehammerPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.Spear, Prefab = spearPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.BoStaff, Prefab = boStaffPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.Chain, Prefab = chainPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.KnightHelmet, Prefab = knightHelmetPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.FarmerHat, Prefab = farmerHatPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.PlasticBag, Prefab = plasticBagPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.ClawSkull, Prefab = clawSkullPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.SquirrelMask, Prefab = squirrelMaskPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.ThreeDGlasses, Prefab = threeDGlassesPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.RoundShield, Prefab = roundShieldPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.RiotShield, Prefab = riotShieldPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.Flamethrower, Prefab = flamethrowerPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.AK47, Prefab = ak47Prefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.Shotgun, Prefab = shotgunPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.RPG, Prefab = rpgPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.PistolAmmo, Prefab = pistolAmmoPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.RifleAmmo, Prefab = rifleAmmoPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.ShotgunShells, Prefab = shotgunShellsPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.RpgRockets, Prefab = rpgRocketsPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.LaserPistol, Prefab = laserPistolPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.LaserRifle, Prefab = laserRiflePrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.EnergyCells, Prefab = energyCellsPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.SprayCan, Prefab = sprayCanPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.PhizzCan, Prefab = phizzCanPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.OilCan, Prefab = oilCanPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.PhizzBottle, Prefab = phizzBottlePrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.PhizzPlasticBottle, Prefab = phizzPlasticBottlePrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.PlasticBottle, Prefab = plasticBottlePrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.PhizzTwoLitre, Prefab = phizzTwoLitrePrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.TwoLitreBottle, Prefab = twoLitreBottlePrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.WaterBottle, Prefab = waterBottlePrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.EmptyWaterBottle, Prefab = emptyWaterBottlePrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.ArcaneStaff, Prefab = arcaneStaffPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.FireballStaff, Prefab = fireballStaffPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.IceShardStaff, Prefab = iceShardStaffPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.WaterStaff, Prefab = waterStaffPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.FlameStaff, Prefab = flameStaffPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.LavaStaff, Prefab = lavaStaffPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.VenomStaff, Prefab = venomStaffPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.ArcaneBeamStaff, Prefab = arcaneBeamStaffPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.HealingStaff, Prefab = healingStaffPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.Flashlight, Prefab = flashlightPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.FrostStaff, Prefab = frostStaffPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.MagicWand, Prefab = magicWandPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.MagicStaff, Prefab = magicStaffPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.WraithStaff, Prefab = wraithStaffPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.Grenade, Prefab = grenadePrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.Semtex, Prefab = semtexPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.WoodenBoomerang, Prefab = boomerangPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.GiantBoomerang, Prefab = giantBoomerangPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.IronSpikedGiantBoomerang, Prefab = ironSpikedBoomerangPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.JerryCan, Prefab = gasCanPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.Bow, Prefab = bowPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.Crossbow, Prefab = crossbowPrefab },
                    new CityX.Character.Inventory.ItemPrefabEntry
                        { ItemId = CityX.Items.ItemRegistry.Slingshot, Prefab = slingshotPrefab },
                };
                // Every colourway of the fingerless gloves (FingerlessGloveColourways).
                var withGloves = new List<CityX.Character.Inventory.ItemPrefabEntry>(inventory.ItemPrefabs);
                withGloves.AddRange(CityX.WearablesEditor.FingerlessGlovesBuilder.BuildAll());
                // Every colourway of the fitted cap (FittedCapColourways, docs/FITTED_CAP.md).
                withGloves.AddRange(CityX.WearablesEditor.FittedCapBuilder.BuildAll());
                // Every colourway of the cape (CapeColourways, docs/CAPE.md).
                withGloves.AddRange(CityX.WearablesEditor.CapeBuilder.BuildAll());
                // Every colourway of the hoodie (HoodieColourways, docs/HOODIE.md).
                withGloves.AddRange(CityX.WearablesEditor.HoodieBuilder.BuildAll());
                // The brick and the rock (ThrowingStoneKinds, docs/BRICK_AND_ROCK.md).
                withGloves.AddRange(CityX.WeaponsEditor.ThrowingStoneBuilder.BuildAll());
                // The other glass bottles (GlassBottleKinds; the first is listed above).
                foreach (CityX.Items.GlassBottleKinds.Kind kind in CityX.Items.GlassBottleKinds.All)
                {
                    GameObject otherBottle = AssetDatabase.LoadAssetAtPath<GameObject>(CityX.Items.GlassBottleKinds.PrefabPath(kind.ItemId));
                    if (kind.ItemId != CityX.Items.GlassBottleKinds.Classic && otherBottle != null)
                    {
                        withGloves.Add(new CityX.Character.Inventory.ItemPrefabEntry { ItemId = kind.ItemId, Prefab = otherBottle });
                    }
                }
                inventory.ItemPrefabs = withGloves.ToArray();

                // --- the grapple swing. Aim (left-click while a grappling
                // --- hook is equipped), fire, and it owns the whole
                // --- movement frame for as long as the rope is attached --
                // --- see GrappleSwing's own doc comment.
                var grappleSwing = player.AddComponent<CityX.Character.GrappleSwing>();
                playerGrappleSwing = grappleSwing;
                // See GrappleSwing.SwingCameraDistance's own doc comment --
                // pulls the camera back for the duration of a swing so the
                // reach pose never has to fight for room this close to a
                // wall-pulled-in camera.
                grappleSwing.OrbitCamera = follow;

                // --- the fireball spell. Innate, not equipped -- see
                // --- FireballCaster's own doc comment for why this lives
                // --- directly on the player rather than behind a pickup
                // --- like the sword/jetpack above.
                // THE INNATE ABILITIES -- the fireball (key 1), the ice shards (key 3) and the sword's crescent wave (key 7) -- go on through
                // PlayerAbilityWiring, the one list shared with the NetworkedPlayer.prefab that every joining player is spawned as. The projectile
                // prefabs are (re)built first; the wiring loads them by path.
                CityX.WeaponsEditor.FireballProjectileBuilder.Build();
                CityX.WeaponsEditor.IceShardBuilder.Build();
                CityX.WeaponsEditor.PoisonGasBuilder.Build();
                CityX.WeaponsEditor.SwordWaveBuilder.Build();
                CityX.WeaponsEditor.AcidRainBuilder.Build();
                CityX.CharacterEditor.PlayerAbilityWiring.AddAbilities(player);
            }
            else
            {
                Debug.LogWarning("CityX: no player prefab -- leaving the flycam enabled.");
            }

            // --- the clock. Added after the camera because it drives the
            // --- camera's background colour, which has to keep matching the
            // --- fog or the streamed world's edge becomes a visible wall.
            var cycleObject = new GameObject("DayNightCycle");
            DayNightCycle cycle = cycleObject.AddComponent<DayNightCycle>();
            cycle.Sun = sun;
            cycle.Moon = moon;
            cycle.Sky = camera;
            cycle.SkyDome = skyDome;
            cycle.LitWindows = litGlass;
            cycle.TimeOfDay = SkyCycle.StartSeconds;
            cycle.Apply(SkyCycle.At(SkyCycle.StartSeconds));

            camera.clearFlags = CameraClearFlags.Skybox;

            // --- the grade. A global volume, which is how a URP scene gets one
            // --- at all: without it the pipeline does no tonemapping and every
            // --- highlight clips flat to white. See EnsureGradeProfile.
            var gradeObject = new GameObject("PostProcessing");
            var volume = gradeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 0.0f;
            volume.sharedProfile = grade;

            // The night grade over it, weighted by the dark (DayNightCycle.NightGrade).
            var nightGradeObject = new GameObject("NightGrade");
            var nightVolume = nightGradeObject.AddComponent<Volume>();
            nightVolume.isGlobal = true;
            nightVolume.priority = 1.0f;
            nightVolume.weight = 0.0f;
            nightVolume.sharedProfile = EnsureNightGradeProfile();
            cycle.NightGrade = nightVolume;
            cycle.Apply(SkyCycle.At(SkyCycle.StartSeconds));

            // Distance fog -- pushed back out again, an explicit ask to move
            // AWAY from city.tscn's own hazy/overcast reference look this
            // time ("increase the render distance, get rid of the fog...
            // as real as possible"), the opposite direction from the fog
            // history above this comment used to explain. 35m/88m (city.tscn's
            // own fog_depth_begin/fog_depth_end) fogged out a city block
            // before you could see across it; not zeroed out entirely,
            // since a true zero-fog horizon reads flatter and LESS real
            // than a AAA reference like this was asked to match, not
            // more -- a light, distant haze is itself part of what makes a
            // skyline read as atmospheric depth rather than a cardboard
            // cutout. Timed to the new RadiusChunks below: fog is
            // essentially invisible at ordinary street-level sightlines and
            // only softens the skyline right around where the streamed
            // world actually ends, so raising the render distance doesn't
            // just trade a fog wall for a pop-in wall at a farther radius.
            // A GENUINE COMPROMISE, not a value chosen with total confidence.
            // DayNightCycle.Apply's own comment on Sky.backgroundColor names
            // the reason fog existed at all: "the streamed world ends at a
            // hard edge, and the only thing hiding it is fog the same colour
            // as what is behind it." Confirmed directly by rendering from an
            // elevated vantage with fog pushed out to 720m -- the edge is
            // NOT primarily a distance problem (extending fogEndDistance
            // made no visible difference), it's an ANGLE problem: the sky
            // dome's own ground-facing hemisphere (GroundBottomColour, also
            // used as rooftop reflection ambient -- see DayNightCycle's own
            // comment -- so not a colour safe to just flatten to match the
            // horizon without risking every roof's own lighting) shows
            // through at a shallow downward look from height at distances
            // well under any fog end distance still worth having for a
            // clear street-level view. Linear distance fog cannot solve an
            // angle-shaped problem. 150m/380m is short enough to still mask
            // that seam at ordinary jetpack-rooftop heights while being a
            // real, clearly-visible improvement over the original 35m/88m
            // at street level (confirmed by render) -- a proper fix would
            // need something angle-aware or a ground plane that actually
            // extends to the horizon, both bigger jobs than this pass.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = ClearFogStartMetres;
            RenderSettings.fogEndDistance = ClearFogEndMetres;

            // --- rain's own environmental reach, wired here rather than
            // --- where Rain itself was built above: `rain` there is a local
            // --- variable scoped inside the earlier `if (playerPrefab !=
            // --- null)` block, and Sun/grade/fog all only exist (or are
            // --- only in their final form) by this point in the method --
            // --- same FindFirstObjectByType late-wiring idiom the console
            // --- lookup just below already uses, and unambiguous for the
            // --- same reason: there is only ever one RainEffect in this
            // --- scene, unlike the several Ragdolls the comment above
            // --- Ragdoll playerRagdoll already warns about.
            RainEffect rainEffect = Object.FindFirstObjectByType<RainEffect>();
            if (rainEffect != null)
            {
                rainEffect.Sun = sun;
                rainEffect.Cycle = cycle;
                rainEffect.Grade = grade;
                rainEffect.WetGroundMaterials = new[] { ground, pavement, structure };
                // The DRY look, stated from the same constants that built the materials, so the
                // rain never has to trust what the files say (see RainEffect.DryGroundColours).
                rainEffect.DryGroundColours = new[] { Color.white, Color.white, Color.white };
                rainEffect.DryGroundSmoothness = new[] { GroundDrySmoothness, PavementDrySmoothness, ConcreteDrySmoothness };
                // The EXACT same numbers set on RenderSettings two lines
                // above -- see RainEffect.ClearFogStart's own doc comment
                // for why these are passed in explicitly rather than read
                // back from RenderSettings at runtime.
                rainEffect.ClearFogStart = RenderSettings.fogStartDistance;
                rainEffect.ClearFogEnd = RenderSettings.fogEndDistance;

                // Snow (2026-11-05, docs/SNOW.md), on the scene's root rather than the player as rain is, since the baked player is switched off on a friend's machine.
                var snowObject = new GameObject("Snow");
                SnowEffect snow = snowObject.AddComponent<SnowEffect>();
                snow.FlakeMaterial = EnsureSnowfallMaterial();
                snow.Rain = rainEffect;
                snow.Cycle = cycle;
                snow.Sun = sun;
                snow.ClearFogStart = RenderSettings.fogStartDistance;
                snow.ClearFogEnd = RenderSettings.fogEndDistance;
                SnowTracks tracks = snowObject.AddComponent<SnowTracks>();
                tracks.PrintMaterial = EnsureSnowPrintMaterial();
                tracks.BreathMaterial = EnsureSplashMaterial();
            }

            // --- the dev console. Backtick opens it. Wired here rather than
            // --- shipped as a prefab because half of what it drives only
            // --- exists in a scene, and a prefab of empty slots is the exact
            // --- class of mistake the capture rig has already been caught by.
            CityX.UI.DevConsoleView console = CityX.UIEditor.DevConsoleBuilder.AddToScene(
                Object.FindFirstObjectByType<PlayerVitals>(),
                rainEffect,
                cycle,
                cameraObject.GetComponent<FlyCamera>(),
                RadioBuilder.Build(),
                mustangPrefab,
                Object.FindFirstObjectByType<PlayerInputReader>(),
                Object.FindFirstObjectByType<ThirdPersonCamera>());
            console.HeatPressPrefab = CityX.WearablesEditor.HeatPressBuilder.Build();
            EditorUtility.SetDirty(console);

            // Watches the player's own rig every real frame during ordinary
            // play and logs a full snapshot the instant it looks distorted
            // -- see PoseDistortionWatchdog's own class doc comment for why
            // this exists instead of another synthetic diagnostic.
            //
            // IsConsoleOpen IS DELIBERATELY NOT WIRED HERE -- Bug,
            // found chasing the grapple/console distortion report: a
            // System.Func<bool> field can never survive Unity's own scene
            // serialization, so an assignment made here, while BUILDING the
            // scene in batch mode, is silently gone the moment this saved
            // scene is reopened for real play -- every real session ran with
            // it permanently null. See DevConsoleView.Bind's own doc comment
            // for the real fix: wired at ACTUAL RUNTIME instead, from the
            // console's own Awake, which is not scene-serialization-dependent.
            if (playerObjectForWatchdog != null)
            {
                var watchdog = playerObjectForWatchdog.AddComponent<PoseDistortionWatchdog>();
                watchdog.Swing = playerGrappleSwing;
                watchdog.Locomotion = playerLocomotion;
            }

            // --- multiplayer: turns a live FishNet session into more than
            // --- one visible player. No-op for Singleplayer (checked at
            // --- runtime, see NetworkedPlayerSpawner's own doc comment) --
            // --- the baked player above works exactly as it always has when
            // --- nobody hosted or joined anything on the title screen.
            //
            // NETWORKING COMPONENTS GO DIRECTLY ON THIS ONE SCENE INSTANCE,
            // NOT ON Player.prefab ITSELF -- Player.prefab is Object.
            // Instantiate'd by roughly 80 pre-existing PlayMode tests with
            // no NetworkManager involved at all, and FishNet's own
            // NetworkObject.Awake() unconditionally errors for any instance
            // that is neither a real scene object nor spawned through
            // FishNet's own object pool. THIS instance IS a real scene
            // object once OnValidate assigns it a genuine SceneId (which
            // only happens with it parented into an actual, loaded scene --
            // a prefab asset in isolation has no scene to assign one from),
            // so it does not hit that gap. Joining peers get a SEPARATE
            // derived prefab instead (NetworkedPlayerBuilder), spawned
            // through the object pool -- see NetworkedPlayerSpawner's own
            // doc comment for why a clone needs that different mechanism
            // even though it is never this exact GameObject.
            if (playerObjectForWatchdog != null)
            {
                NetworkObject bakedNetworkObject = playerObjectForWatchdog.AddComponent<NetworkObject>();
                playerObjectForWatchdog.AddComponent<CityX.Character.NetworkedBodyMotion>();
                playerObjectForWatchdog.AddComponent<CityX.Character.NetworkedPlayerIdentity>();
                playerObjectForWatchdog.AddComponent<CityX.Character.NetworkedAnimatorSync>();
                playerObjectForWatchdog.AddComponent<CityX.Character.NetworkedAbilitySync>();
                CityX.CharacterEditor.NetworkedPlayerWiring.AddSharedState(playerObjectForWatchdog, false);
                // Same view-distance culling the derived clone prefab gets
                // just below (NetworkedPlayerBuilder.Build) -- without this,
                // the HOST's own baked body would observe (and be observed
                // by) every other player regardless of distance even though
                // every joining clone already correctly culls. See
                // NetworkedPlayerIdentity.ViewRadius's own doc comment.
                CityX.CharacterEditor.NetworkedPlayerBuilder.AddViewDistanceObserver(playerObjectForWatchdog);
                // OnValidate is what actually assigns a real SceneId (and
                // the WasActiveDuringEdit flag) -- Unity calls it
                // automatically after an Editor AddComponent normally, but
                // never during a headless -batchmode script's own call, so
                // it is forced directly. Internal, not private -- and
                // reflection, not SendMessage, reaches it: see
                // NetworkedPlayerReserialize's own doc comment for why
                // SendMessage("OnValidate", ...) looked like it worked but
                // silently never actually ran (this is also why every real
                // Play session logged "is expected to be initialized but
                // was not" regardless of this call -- SceneId stayed 0).
                // ReserializeSceneObject, not the plain per-object call --
                // THIS instance is a real scene object and needs an actual
                // SceneId assigned (see that method's own doc comment for
                // why the obvious "setSceneId: true" one-liner silently
                // does nothing). The derived NetworkedPlayer.prefab built
                // just below is a pure prefab asset and must NOT get one,
                // hence its own call in NetworkedPlayerBuilder uses the
                // plain per-object path instead.
                CityX.CharacterEditor.NetworkedPlayerReserialize.ReserializeSceneObject(
                    bakedNetworkObject, scene);

                GameObject networkedPlayerPrefab = CityX.CharacterEditor.NetworkedPlayerBuilder.Build();

                // HAIR ON THE JOINING PLAYER'S BODY TOO. Only the baked player above was given the hair component (HairAssets.AddTo, near the top of
                // this method), so a joining player had no hair at all and nobody's hairstyle could show on a copy of their body: the appearance
                // broadcast (NetworkedPlayerIdentity) found nothing to put it on. Done on the saved prefab, after the networking components exist.
                if (networkedPlayerPrefab != null)
                {
                    string networkedPath = AssetDatabase.GetAssetPath(networkedPlayerPrefab);
                    GameObject networkedContents = PrefabUtility.LoadPrefabContents(networkedPath);
                    CityX.UIEditor.HairAssets.AddTo(networkedContents);
                    PrefabUtility.SaveAsPrefabAsset(networkedContents, networkedPath);
                    PrefabUtility.UnloadPrefabContents(networkedContents);
                }

                // The enemies a session shares (2026-10-27): a networked variant of each, spawned by /spawn through the server (EnemyNetwork below).
                networkedEnemies = CityX.CharacterEditor.NetworkedEnemyBuilder.BuildAll();

                var spawnPointObject = new GameObject("NetworkSpawnPoint");
                spawnPointObject.transform.position = playerObjectForWatchdog.transform.position;

                var spawner = new GameObject("NetworkedPlayerSpawner").AddComponent<CityX.Character.NetworkedPlayerSpawner>();
                spawner.LocalPlayer = bakedNetworkObject;
                spawner.PlayerPrefab = networkedPlayerPrefab;
                spawner.SpawnPoint = spawnPointObject.transform;
            }

            // --- the pause menu. Escape opens it; it guards itself against
            // --- opening on top of the console above.
            CityX.UI.PauseMenuView pause = CityX.UIEditor.PauseMenuBuilder.AddToScene(
                console, Object.FindFirstObjectByType<CityX.Character.PlayerVoiceCapture>());

            GameObject streamerObject = new GameObject("CityStreamer");
            CityStreamer streamer = streamerObject.AddComponent<CityStreamer>();
            streamer.WorldSeed = WorldSeed;
            // 24, not the original 14 (336m -> 576m) -- an explicit "increase
            // the render distance" ask. ChunkBuildBudgetPerFrame already caps
            // new chunks built per frame regardless of radius, so this raises
            // steady-state chunk count/memory, not a one-frame hitch when the
            // streamed edge moves. See the fog comment above for how its own
            // distances were retimed to this new edge.
            streamer.RadiusChunks = ViewRadiusChunks;   // 30 since 2026-10-09 (was 24): "can we up the render distance?"
            // The spawn above is for the world at the scale in force NOW; the game may run at another, so the streamer re-places the player.
            streamer.PlaceAtSpawn = true;
            streamer.GroundMaterial = ground;
            streamer.PavementMaterial = pavement;
            streamer.StructureMaterial = structure;
            streamer.LiftMaterial = FacadeTextureBuilder.EnsureLiftMaterial();
            streamer.DarkGlassMaterial = darkGlass;
            streamer.LitGlassMaterial = litGlass;
            streamer.CrackedGlassMaterial = crackedGlass;
            streamer.CrackDecalMaterial = crackDecal;
            streamer.RoomGlowMaterial = EnsureRoomGlowMaterial();
            streamer.WindowLightMaterial = EnsureWindowLightMaterial();
            // Every room's light switch (E at the switch), and keeping everyone's switches the same in a session.
            streamerObject.AddComponent<LightSwitchInteractor>();
            streamerObject.AddComponent<SeatTargets>();   // the benches and chairs near the player, as things E sits on
            streamerObject.AddComponent<MirrorView>().MirrorMaterial = EnsureMirrorMaterial();   // the reflection in the mirror the player is at
            streamerObject.AddComponent<CityX.Character.RoomLightsNetwork>();
            streamerObject.AddComponent<CityX.Character.RunningWaterNetwork>();   // the showers left running, the same for everybody
            // Claimed rooms (2026-12-02, docs/HOMES.md): the furniture in them and the found furniture, putting it down, the same on every machine.
            streamerObject.AddComponent<HomeFurnitureView>().Streamer = streamer;
            streamerObject.AddComponent<FurniturePlacer>();
            streamerObject.AddComponent<CityX.Character.HomesNetwork>();
            // The doors onto the balconies (2026-10-15): walked into or E to open, kept the same on every machine.
            streamerObject.AddComponent<BalconyDoorInteractor>();
            streamerObject.AddComponent<CityX.Character.BalconyDoorsNetwork>();
            // Broken glass (2026-10-16): a window or a door's glass another player broke is broken here too.
            streamerObject.AddComponent<CityX.Character.GlassDamageNetwork>();
            // Old Guy's house (2026-10-31): its front door's planks and its windows, broken on one machine, are broken on every machine.
            streamerObject.AddComponent<CityX.Character.TutorialHouseNetwork>();
            // Dropped items (2026-10-17): the weapon a player let go of when they died lies on every machine, and only one player gets it.
            streamerObject.AddComponent<CityX.Character.DroppedItemsNetwork>();
            // The weather (2026-11-05): the same for every player, a joining one told how it is (docs/SNOW.md).
            streamerObject.AddComponent<CityX.Character.NetworkedWeather>();
            // The traffic lights' clock (2026-11-05): the session's own, so every player sees the same light (docs/TRAFFIC_CONTROL.md).
            streamerObject.AddComponent<CityX.Character.NetworkedSignalClock>();
            // The time of day (2026-11-28): the server's, every player's sky at the same hour, a joining one told it; /time changes it for all.
            streamerObject.AddComponent<CityX.Character.NetworkedTimeOfDay>();
            // Enemies (2026-10-27): /spawn in a session asks the server, and every player sees and fights what it spawns.
            streamerObject.AddComponent<CityX.Character.EnemyNetwork>().Kinds = networkedEnemies;
            // The world's own enemies (2026-11-14, docs/MOB_SPAWNING.md): ghosts and monsters in the streets, humanoids in the buildings,
            // kept round each machine's player; in a session asked of the server through EnemyNetwork.
            var mobs = streamerObject.AddComponent<MobSpawner>();
            mobs.Streamer = streamer;
            mobs.WraithPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Wraith.prefab");
            mobs.CrimsonClawPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/CrimsonClaw.prefab");
            mobs.ShootaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Shoota.prefab");
            mobs.HoboPrefabs = hoboPrefabs;
            mobs.PlastivorePrefabs = plastivorePrefabs;
            // Graffiti (2026-10-15): pieces painted with a spray can, kept the same on every machine, drawn lit (GraffitiPaint.mat).
            streamerObject.AddComponent<CityX.Character.GraffitiNetwork>().PaintMaterial = CityX.WeaponsEditor.SprayCanBuilder.EnsureGraffitiMaterial();
            // Shirt designs pressed at a heat press, and the presses themselves, the same on every machine (docs/HEAT_PRESS.md).
            streamerObject.AddComponent<CityX.Character.DesignNetwork>();
            streamerObject.AddComponent<CityX.Character.ReportNetwork>();
            streamerObject.AddComponent<CityX.Wearables.HeatPressNetwork>().PressPrefab = CityX.WearablesEditor.HeatPressBuilder.Build();
            streamer.RoadLineMaterial = roadLine;
            streamer.CrosswalkMaterial = crosswalk;
            streamer.DoorMaterial = door;
            streamer.DoorHandleMaterial = doorHandle;
            streamer.GuardRailMaterial = guardRail;
            streamer.SignalLampMaterial = EnsureSignalLampMaterial();
            streamer.BenchMaterial = benchWood;
            streamer.BookMaterial = bookStand;
            streamer.GrassMaterial = grass;
            streamer.BarkMaterial = benchWood;

            // Punching a window is the streamer's business because the damage
            // is: chunks come and go, the record of what is broken does not.
            GlassBreaker breaker = streamerObject.AddComponent<GlassBreaker>();
            breaker.CrackSounds = new[] { LoadClip("glass_crack") };
            breaker.BreakSounds = new[] { LoadClip("glass_break") };
            breaker.ShardPrefab = shards;
            streamer.Viewer = cameraObject.transform;
            console.Streamer = streamer;

            // --- Old Guy's house (docs/OLD_GUYS_HOUSE.md): built in code when the game starts, on the land the world keeps for it beside the spawn,
            // --- where the streamer stands it.
            var tutorialHouse = new GameObject("OldGuysHouse").AddComponent<OldGuysHouseSite>();
            tutorialHouse.Structure = structure;
            tutorialHouse.Glass = houseGlass;
            tutorialHouse.IntruderPrefabs = IntruderPrefabsOf(hoboPrefabs);
            tutorialHouse.ShardPrefab = shards;
            tutorialHouse.CrackSounds = breaker.CrackSounds;
            tutorialHouse.BreakSounds = breaker.BreakSounds;
            streamer.TutorialHouse = tutorialHouse;

            // --- The sky hub (docs/SKY_HUB.md): built in code when the world is made, where the streamer stands it.
            var skyHub = new GameObject("SkyHub").AddComponent<SkyHubSite>();
            skyHub.Structure = structure;
            streamer.SkyHub = skyHub;

            // The skyline beyond the streamed city (SkylineStreamer, 2026-10-15: "the render distance on his looks waaay better than ours i want
            // mine like that"): every building past the streamed ring as a box in its own colour, the ground as a floor, out to the fog's end at
            // ClearFogEndMetres, in the same wall and ground materials; the fog that used to hide the ring's edge now hides the skyline's.
            GameObject skylineObject = new GameObject("Skyline");
            SkylineStreamer skyline = skylineObject.AddComponent<SkylineStreamer>();
            skyline.WorldSeed = WorldSeed;
            skyline.GroundMaterial = ground;
            skyline.StructureMaterial = structure;
            skyline.Viewer = cameraObject.transform;

            // --- the loot window: what is in the drawer or cupboard the player opened (docs/LOOTING.md). Builds itself.
            new GameObject("LootWindow").AddComponent<CityX.UI.LootWindowView>();
            // --- one's own furniture looked into, and the words of putting it down (docs/HOMES.md). Build themselves.
            new GameObject("StorageWindow").AddComponent<CityX.UI.StorageWindowView>();
            new GameObject("HomePrompt").AddComponent<CityX.UI.HomePromptView>();
            // --- talking to an NPC and trading with him (docs/HOBO_TALK.md). Build themselves.
            new GameObject("TalkWindow").AddComponent<CityX.UI.TalkWindowView>();
            new GameObject("TradeWindow").AddComponent<CityX.UI.TradeWindowView>();
            // --- the prompt under the crosshair naming the item looked at, and the appraisal card F opens beside it (docs/ITEM_INSPECT.md).
            new GameObject("ItemPrompt").AddComponent<CityX.UI.ItemPromptView>();
            new GameObject("ItemCard").AddComponent<CityX.UI.ItemCardView>();

            // --- the map. M opens it; it guards itself against opening on
            // --- top of the console or while the game is paused.
            var mapPlayer = Object.FindFirstObjectByType<PlayerVitals>();
            CityX.UI.MapPanelView map = null;
            if (mapPlayer != null)
            {
                map = CityX.UIEditor.MapPanelBuilder.AddToScene(
                    streamer,
                    mapPlayer.transform,
                    Object.FindFirstObjectByType<PlayerInputReader>(),
                    Object.FindFirstObjectByType<ThirdPersonCamera>(),
                    console,
                    pause);
            }

            // --- the inventory. I opens it; it guards itself against opening
            // --- on top of the console, the pause menu or the map.
            CityX.UI.InventoryPanelView inventoryView = null;
            var inventoryComponent = Object.FindFirstObjectByType<CityX.Character.Inventory>();
            if (inventoryComponent != null)
            {
                inventoryView = CityX.UIEditor.InventoryPanelBuilder.AddToScene(
                    inventoryComponent,
                    inventoryComponent.gameObject,
                    Object.FindFirstObjectByType<PlayerInputReader>(),
                    Object.FindFirstObjectByType<ThirdPersonCamera>(),
                    console,
                    pause,
                    map);
            }

            // --- chat. Enter opens it; /claim inside it is the only way to
            // --- reach the claim system above. Guards itself against the
            // --- console, the pause menu, the map and the inventory, all of
            // --- which also read Enter or Escape or cover the same part of
            // --- the screen.
            CityX.UI.PlayerChat chat = null;
            if (mapPlayer != null)
            {
                chat = CityX.UIEditor.PlayerChatBuilder.AddToScene(
                    Object.FindFirstObjectByType<CityX.Character.ClaimSystem>(),
                    Object.FindFirstObjectByType<CityX.Character.SpeechBubble>(),
                    Object.FindFirstObjectByType<PlayerInputReader>(),
                    Object.FindFirstObjectByType<ThirdPersonCamera>(),
                    console,
                    pause,
                    map,
                    inventoryView,
                    playerRagdoll);
                pause.Chat = chat;
                if (map != null) map.Chat = chat;
                if (inventoryView != null) inventoryView.Chat = chat;
            }

            // --- the C-menu. C opens it; it guards itself against opening
            // --- on top of the console, the pause menu, the map, the
            // --- inventory or chat, and each of those now also refuses to
            // --- open on top of IT (see the Menu field each just gained) --
            // --- otherwise closing one while the other is still "open"
            // --- would stomp the shared input/camera-enabled state.
            var placeholder = CityX.UIEditor.PlaceholderPanelBuilder.AddToScene(
                Object.FindFirstObjectByType<PlayerInputReader>(),
                Object.FindFirstObjectByType<ThirdPersonCamera>());

            // The book-reading page -- Requested: "add books and when
            // you press E on them it opens a page on screen with text ive
            // prepared but just make the system for now." Same one-shared-
            // instance shape as the placeholder above.
            CityX.UIEditor.BookPanelBuilder.AddToScene(
                Object.FindFirstObjectByType<PlayerInputReader>(),
                Object.FindFirstObjectByType<ThirdPersonCamera>());

            // --- Loadout, the 8-slot equip panel. No dedicated hotkey --
            // --- reached only through the C-menu's Player submenu, which
            // --- has already closed the C-menu by the time it opens.
            CityX.UI.LoadoutPanelView loadoutView = null;
            if (inventoryComponent != null && mapPlayer != null)
            {
                loadoutView = CityX.UIEditor.LoadoutPanelBuilder.AddToScene(
                    inventoryComponent,
                    mapPlayer.gameObject,
                    Object.FindFirstObjectByType<PlayerInputReader>(),
                    Object.FindFirstObjectByType<ThirdPersonCamera>());
            }

            // --- Stats, the level/XP/stat-points panel. Same no-hotkey
            // --- shape as Loadout -- reached only through the C-menu's
            // --- Player submenu.
            CityX.UI.StatsPanelView statsView = null;
            if (mapPlayer != null)
            {
                statsView = CityX.UIEditor.StatsPanelBuilder.AddToScene(
                    mapPlayer,
                    Object.FindFirstObjectByType<PlayerInputReader>(),
                    Object.FindFirstObjectByType<ThirdPersonCamera>());
            }

            // --- ReDraw. Unlike every other panel above, its creator is
            // --- built AT RUNTIME (see RedrawCreatorRuntime's own doc
            // --- comment for why) -- all that has to happen here is wiring
            // --- the one thing runtime code cannot load by path itself:
            // --- the hair mesh/material CharacterCreatorBuilder's own
            // --- AddHair already uses for the title screen.
            CityX.UI.PlayerRedrawStarter redrawStarter = null;
            if (mapPlayer != null)
            {
                redrawStarter = mapPlayer.gameObject.AddComponent<CityX.UI.PlayerRedrawStarter>();
                redrawStarter.InputReader = Object.FindFirstObjectByType<PlayerInputReader>();
                redrawStarter.OrbitCamera = Object.FindFirstObjectByType<ThirdPersonCamera>();
                redrawStarter.HairMeshes = CityX.UIEditor.HairAssets.StyleMeshes();
                redrawStarter.HairMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/CityX/Character/Materials/Hair.mat");
                if (redrawStarter.HairMeshes.Length == 0 || System.Array.IndexOf(redrawStarter.HairMeshes, null) >= 0
                    || redrawStarter.HairMaterial == null)
                {
                    // CharacterCreatorBuilder.HairMaterial() creates Hair.mat
                    // the first time the title screen is built -- if that has
                    // never happened, ReDraw still works, it just leaves the
                    // hair unrendered rather than throwing.
                    Debug.LogWarning("CityX: no hair mesh/material -- build the title screen " +
                                     "scene once so ReDraw has one to reuse.");
                }
            }

            CityX.UI.PlayerMenuView playerMenu = null;
            if (mapPlayer != null)
            {
                playerMenu = CityX.UIEditor.PlayerMenuBuilder.AddToScene(
                    mapPlayer.gameObject,
                    cameraObject.transform,
                    Object.FindFirstObjectByType<PlayerInputReader>(),
                    Object.FindFirstObjectByType<ThirdPersonCamera>(),
                    console,
                    pause,
                    map,
                    inventoryView,
                    chat,
                    loadoutView,
                    statsView,
                    placeholder,
                    redrawStarter);
                map.Menu = playerMenu;
                if (inventoryView != null) inventoryView.Menu = playerMenu;
                if (chat != null) chat.Menu = playerMenu;
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"CityX: massing scene written to {ScenePath}");
        }

        /// <summary>
        /// Creates or updates a URP Lit material using one of the generated
        /// textures. Updating in place rather than replacing keeps the scene's
        /// reference to it valid across rebuilds.
        /// </summary>
        /// <param name="metresPerTile">
        /// How much world the texture covers. Tiling is its reciprocal, because
        /// UVs are in metres.
        /// </param>
        /// <summary>
        /// An enemy built in one of the owner's characters wears its hair too (Crazy Guy: guycrazy's kick hair): the body comes without the hair
        /// component, which HairAssets (UI.Editor, reached from here) adds as it does the player's, then styled and coloured as the character is.
        /// Only the style and colour are saved, not the hair styling builds: the component grows its own at spawn, and a built one saved in the
        /// prefab stayed on as a second, undyed (gold) head of hair inside the first (owner, 2026-11-17: "two hairstyles clipping").
        /// </summary>
        /// <summary>The intruder in Old Guy's house: each hobo look with OldGuysHouseSite.IntruderWeapon, out of HoboBuilder.BuildAll's prefabs (HoboKinds.All's order).</summary>
        private static GameObject[] IntruderPrefabsOf(GameObject[] hoboPrefabs)
        {
            int weapons = CityX.Character.HoboKinds.Weapons.Length;
            int weapon = System.Array.IndexOf(CityX.Character.HoboKinds.Weapons, OldGuysHouseSite.IntruderWeapon);
            var intruders = new GameObject[CityX.Character.HoboKinds.Looks.Length];
            for (int look = 0; look < intruders.Length; look++)
            {
                intruders[look] = hoboPrefabs[look * weapons + weapon];
            }
            return intruders;
        }

        private static void WearTheLooksHair(GameObject prefab, string lookPath)
        {
            CityX.Core.CharacterSave look = CityX.WeaponsEditor.DuelistBuilder.Look(lookPath);
            if (prefab == null || look == null)
            {
                return;
            }
            string path = AssetDatabase.GetAssetPath(prefab);
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                CharacterHair hair = CityX.UIEditor.HairAssets.AddTo(contents);
                if (hair != null)
                {
                    hair.SetStyle(look.HairStyle);
                    hair.SetColour(look.HairColour);
                    hair.SetBeard(look.Beard);   // (owner, 2026-11-24: "the hobos dont have their beards")
                    if (hair.Worn != null)
                    {
                        Object.DestroyImmediate(hair.Worn.gameObject);
                    }
                    if (hair.BeardWorn != null)
                    {
                        Object.DestroyImmediate(hair.BeardWorn.gameObject);   // grown again at spawn, as the hair is
                    }
                    PrefabUtility.SaveAsPrefabAsset(contents, path);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        /// <summary>
        /// The sky dome. Its colours are overwritten by DayNightCycle every
        /// frame; what is set here is the geometry of the gradient -- the two
        /// curves and the glow -- which does not change with the time of day.
        /// </summary>
        private static Material EnsureSkyMaterial()
        {
            string path = $"{MaterialDirectory}/CityXSky.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("CityX/ProceduralSky");
                if (shader == null)
                {
                    Debug.LogError("CityX: CityXProceduralSky.shader missing -- the sky will " +
                                   "fall back to a flat clear colour.");
                    return null;
                }
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetFloat("_SkyCurve", SkyCycle.SkyGradientCurve);
            material.SetFloat("_GroundCurve", SkyCycle.GroundGradientCurve);
            material.SetFloat("_SunAngularRadius", SkyCycle.SunAngularRadius);
            material.SetFloat("_MoonAngularRadius", SkyCycle.MoonAngularRadius);
            material.SetFloat("_SunAngleMax", SkyCycle.GlowRadiusDegrees);
            material.SetFloat("_SunCurve", SkyCycle.GlowCurve);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// How far the city streams in full, in 24 m chunks (30 = 720 m), and the clear-weather fog distances: the haze is total at the fog end,
        /// which must stay inside what is drawn. 24 / 150-380 m until 2026-10-09, when the owner asked for more render distance -- the streamed city
        /// then reached 576 m but the fog hid everything past 380; 30 / 460-690 m from then; and since 2026-10-15 the skyline tier
        /// (SkylineStreamer: the buildings as boxes in their own colours out to 2200 m) carries the city on past the streamed ring, so the fog's end
        /// went out to the skyline's edge and its start to 600 m: the near city stays clear, the far one melts into the sky (CityHaze's edge fade
        /// runs from half way between the two to the end).
        /// </summary>
        public const int ViewRadiusChunks = 30;
        public const float ClearFogStartMetres = 600.0f;
        public const float ClearFogEndMetres = SkylineStreamer.RadiusMetres;

        /// <summary>Stops of exposure added before the tonemap (0: the sun and sky are already tuned for the neutral curve).</summary>
        public const float GradeExposure = 0.0f;

        /// <summary>Split toning's tint for the shade (grey 0.5 is none): a little blue.</summary>
        public static readonly Color GradeShadowTone = new Color(0.48f, 0.495f, 0.525f);

        /// <summary>Split toning's tint for the light: a little warm.</summary>
        public static readonly Color GradeHighlightTone = new Color(0.535f, 0.51f, 0.475f);

        /// <summary>
        /// The night grade, blended over the day grade by DayNightCycle as the light goes. First built (2026-10-09) on the research line that night
        /// should FEEL dark without BEING dark: +0.7 stops, less saturation, blue shadows -- and the owner rejected the result the same day as a
        /// grey wash ("at nighttime it needs to be darker ... get rid of this greyish hue", "almost pitch black at night like minecraft"). Now it
        /// lifts nothing and greys nothing: the day grade's exposure, a little more contrast so the dark stays dark, full colour, no toning.
        /// </summary>
        private static VolumeProfile EnsureNightGradeProfile()
        {
            string path = $"{MaterialDirectory}/CityNightGrade.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            if (!profile.TryGet(out ColorAdjustments adjustments))
            {
                adjustments = profile.Add<ColorAdjustments>();
                AssetDatabase.AddObjectToAsset(adjustments, profile);   // see EnsureGradeProfile: Add alone never saves it
            }
            adjustments.active = true;
            adjustments.postExposure.overrideState = true;
            adjustments.postExposure.value = GradeExposure + NightExposureLift;
            adjustments.contrast.overrideState = true;
            adjustments.contrast.value = 0.0f;   // contrast on a near-black night only crushed it to black
            adjustments.saturation.overrideState = true;
            adjustments.saturation.value = 0.0f;

            if (!profile.TryGet(out SplitToning splitToning))
            {
                splitToning = profile.Add<SplitToning>();
                AssetDatabase.AddObjectToAsset(splitToning, profile);
            }
            splitToning.active = false;   // no tint: the blue toning was half the grey-blue wash
            splitToning.shadows.overrideState = true;
            splitToning.shadows.value = new Color(0.43f, 0.47f, 0.55f);   // a little blue in the dark only: a lit room stays warm
            splitToning.highlights.overrideState = true;
            splitToning.highlights.value = new Color(0.60f, 0.54f, 0.46f);
            splitToning.balance.overrideState = true;
            splitToning.balance.value = 25.0f;

            EditorUtility.SetDirty(profile);
            return profile;
        }

        /// <summary>How much more exposure the night grade has than the day grade, stops.</summary>
        private const float NightExposureLift = 0.0f;   // 0.7 lifted the whole night into a grey wash

        /// <summary>
        /// The grade: a tonemap and a small contrast/saturation lift, matching
        /// city.tscn's own Environment.
        ///
        /// THE TONEMAP IS THE POINT. Without one the renderer's HDR output is
        /// simply clamped, so every sunlit concrete face lands on flat white
        /// with no roll-off and no highlight detail -- which is most of what
        /// "the graphics looked worse" actually was, and why the sun had to be
        /// held down to 1.15 to be bearable at all.
        ///
        /// ONE HONEST DIVERGENCE: Godot uses AgX (tonemap_mode 4). URP offers
        /// None, Neutral and ACES, and has no AgX. NEUTRAL is the closer of the
        /// two, because both it and AgX preserve hue as they compress; ACES
        /// applies a strong S-curve and visibly shifts blues toward purple and
        /// oranges toward yellow, which would pull the sunset and the sky dome
        /// away from the values Godot tuned. Swap the mode below if a punchier
        /// image is wanted over a faithful one.
        /// (2026-10-09: ACES tried and reverted -- see the tonemapping line below.)
        /// </summary>
        private static VolumeProfile EnsureGradeProfile()
        {
            string path = $"{MaterialDirectory}/CityGrade.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            // Bug, found and fixed in the same session as the
            // vignette/chromatic-aberration additions below: VolumeProfile.
            // Add<T> only appends the new component to the profile's own
            // in-memory list -- it never calls AssetDatabase.AddObjectToAsset,
            // so a component created this way was NEVER actually written
            // into CityGrade.asset as a real sub-asset. Confirmed directly
            // in the committed file (git history back to the commit that
            // introduced this method): its own `components:` list has
            // always serialized as three `{fileID: 0}` NULLS. Loading that
            // file back gives a VolumeProfile with ZERO real overrides, so
            // this method's own tonemapping/bloom/etc. were being rebuilt
            // in memory and thrown away on every single scene rebuild --
            // the tonemap, the bloom, the colour grade have never actually
            // been active in the real game, exactly the "HDR simply
            // clamped, every sunlit face flat white" failure mode
            // Tonemapping's own doc comment already warned about, just
            // never actually prevented. AddObjectToAsset ONLY on first
            // creation (the guard below already only enters when the
            // component does not exist yet) is what actually embeds it.
            if (!profile.TryGet(out Tonemapping tonemapping))
            {
                tonemapping = profile.Add<Tonemapping>();
                AssetDatabase.AddObjectToAsset(tonemapping, profile);
            }
            tonemapping.active = true;
            tonemapping.mode.overrideState = true;
            // Neutral. ACES was tried (2026-10-09) for a more filmic look and rendered every shaded street canyon -- most of a dense city -- a dark
            // navy with the facades' colours gone; the depth it was after comes from the haze (CityHaze) instead.
            tonemapping.mode.value = TonemappingMode.Neutral;

            // city.tscn's adjustment_contrast / adjustment_saturation, both
            // 1.08. Unity states these as a percentage offset from neutral
            // rather than as a multiplier, so 1.08 is 8.
            if (!profile.TryGet(out ColorAdjustments adjustments))
            {
                adjustments = profile.Add<ColorAdjustments>();
                AssetDatabase.AddObjectToAsset(adjustments, profile);
            }
            adjustments.active = true;
            adjustments.postExposure.overrideState = true;
            adjustments.postExposure.value = GradeExposure;
            adjustments.contrast.overrideState = true;
            adjustments.contrast.value = 8.0f;
            adjustments.saturation.overrideState = true;
            adjustments.saturation.value = 8.0f;

            // Split toning: shade a little cool (lit by the blue sky), sunlight a little warm (lit by the sun). Real light does this; a grade that
            // does it is the cheapest way to separate the lit side of a street from the shaded one.
            if (!profile.TryGet(out SplitToning splitToning))
            {
                splitToning = profile.Add<SplitToning>();
                AssetDatabase.AddObjectToAsset(splitToning, profile);
            }
            splitToning.active = true;
            splitToning.shadows.overrideState = true;
            splitToning.shadows.value = GradeShadowTone;
            splitToning.highlights.overrideState = true;
            splitToning.highlights.value = GradeHighlightTone;
            splitToning.balance.overrideState = true;
            splitToning.balance.value = 0.0f;

            // Bloom, new -- no Godot equivalent to port (city.tscn has none),
            // an explicit ask alongside the fog/render-distance change to
            // read as a more modern, realistic lighting reference rather
            // than a straight match of the original scene. Modest: a real
            // window strip or a car's headlights should glow slightly, nothing
            // should wash out into a soft-focus haze.
            if (!profile.TryGet(out Bloom bloom))
            {
                bloom = profile.Add<Bloom>();
                AssetDatabase.AddObjectToAsset(bloom, profile);
            }
            bloom.active = true;
            bloom.threshold.overrideState = true;
            // A little stronger than it was (1.05 / 0.35): at dusk and night the lit windows (DayNightCycle.WindowGlow) are what the city is
            // made of, and a window that glows into the air around it is what makes a night skyline read as lights rather than as dots.
            bloom.threshold.value = 0.95f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.5f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.65f;
            // CAPPED: no pixel blooms as if brighter than BloomClamp times white. Unity's default cap is 65472, and one glossy pinpoint in the
            // sun (a piece of gore) bloomed into a glare the size of a flashlight's beam (owner, 2026-11-06). Every glow meant to bloom is well
            // under it: a lit window is 2.4, the Wraith's glow 3.
            bloom.clamp.overrideState = true;
            bloom.clamp.value = BloomClamp;

            // Vignette and a touch of chromatic aberration, new -- same
            // "read as a modern AAA reference" ask Bloom's own comment
            // above names. Both kept deliberately subtle: this is a frame
            // finish, not a stylistic filter, and a heavy vignette would
            // fight the wide street canyons this world is built around
            // (their own corners already go dark from the buildings
            // themselves without any help from a post effect).
            if (!profile.TryGet(out Vignette vignette))
            {
                vignette = profile.Add<Vignette>();
                AssetDatabase.AddObjectToAsset(vignette, profile);
            }
            vignette.active = true;
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.2f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.5f;

            if (!profile.TryGet(out ChromaticAberration chromaticAberration))
            {
                chromaticAberration = profile.Add<ChromaticAberration>();
                AssetDatabase.AddObjectToAsset(chromaticAberration, profile);
            }
            chromaticAberration.active = true;
            chromaticAberration.intensity.overrideState = true;
            // 0.08 until this session -- tuned by eye against the maths alone,
            // since renderPostProcessing being off on the camera (see the fix
            // in Build's own camera setup) meant nobody had actually SEEN this
            // effect composited before. At 0.08 the fringing on this city's
            // own hard-edged window grids reads as a lens-error artefact by
            // the time it reaches the frame edge in a wide shot (confirmed via
            // CityMassingCapture's skyline/rooftops screenshots), not as the
            // subtle filmic touch the value was chosen for.
            chromaticAberration.intensity.value = 0.04f;

            // Film grain, new -- same "read as a modern AAA reference" ask as
            // Bloom/Vignette above. Thin preset kept deliberately faint: this
            // is meant to be felt as film texture in flat, evenly-lit
            // surfaces (sky, concrete facades) rather than seen as noise.
            if (!profile.TryGet(out FilmGrain filmGrain))
            {
                filmGrain = profile.Add<FilmGrain>();
                AssetDatabase.AddObjectToAsset(filmGrain, profile);
            }
            filmGrain.active = true;
            filmGrain.type.overrideState = true;
            filmGrain.type.value = FilmGrainLookup.Thin1;
            filmGrain.intensity.overrideState = true;
            filmGrain.intensity.value = 0.12f;
            filmGrain.response.overrideState = true;
            filmGrain.response.value = 0.8f;

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        /// <summary>
        /// The sun's screen-space flare: a bright core, a soft surrounding
        /// halo, and two small off-axis ghosts. All four are procedural SDF
        /// shapes (Circle/Ring), not textures -- there is no flare art in
        /// this project, and URP's own procedural shapes already read as a
        /// convincing disc/ghost without needing any. modulateByLightColor
        /// on the core and halo ties them into SkyCycle's own sun colour for
        /// free, so the flare goes warm at dawn/dusk and white at noon along
        /// with everything else, with no per-frame code needed here.
        /// </summary>
        internal static LensFlareDataSRP EnsureSunLensFlareData()
        {
            string path = $"{MaterialDirectory}/SunLensFlare.asset";
            var data = AssetDatabase.LoadAssetAtPath<LensFlareDataSRP>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<LensFlareDataSRP>();
                AssetDatabase.CreateAsset(data, path);
            }

            var core = new LensFlareDataElementSRP
            {
                flareType = SRPLensFlareType.Circle,
                position = 0.0f,
                localIntensity = 1.0f,
                uniformScale = 0.25f,
                fallOff = 0.6f,
                tint = new Color(1.0f, 0.95f, 0.85f),
                modulateByLightColor = true,
                blendMode = SRPLensFlareBlendMode.Additive,
            };
            var halo = new LensFlareDataElementSRP
            {
                flareType = SRPLensFlareType.Circle,
                position = 0.0f,
                localIntensity = 0.35f,
                uniformScale = 1.4f,
                fallOff = 1.0f,
                tint = new Color(1.0f, 0.9f, 0.75f),
                modulateByLightColor = true,
                blendMode = SRPLensFlareBlendMode.Additive,
            };
            var ghost1 = new LensFlareDataElementSRP
            {
                flareType = SRPLensFlareType.Circle,
                position = 0.6f,
                localIntensity = 0.18f,
                uniformScale = 0.12f,
                fallOff = 0.5f,
                tint = new Color(0.7f, 0.85f, 1.0f),
                blendMode = SRPLensFlareBlendMode.Additive,
            };
            var ghost2 = new LensFlareDataElementSRP
            {
                flareType = SRPLensFlareType.Ring,
                position = -0.4f,
                localIntensity = 0.15f,
                uniformScale = 0.2f,
                ringThickness = 0.35f,
                fallOff = 0.4f,
                tint = new Color(0.85f, 0.75f, 1.0f),
                blendMode = SRPLensFlareBlendMode.Additive,
            };
            data.elements = new[] { core, halo, ghost1, ghost2 };

            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            return data;
        }

        /// <summary>
        /// A raindrop: unlit, transparent, no shadows either way.
        ///
        /// UNLIT ON PURPOSE, which is Godot's own choice. A lit raindrop would
        /// take its brightness from whichever way its quad happened to be
        /// facing, so a curtain of rain would flicker as the camera turned. It
        /// is a pale streak; it should be that pale streak from everywhere.
        /// </summary>
        /// <summary>The traffic lights' lamps: everything it needs rides on the lamps' mesh, so the material is the shader alone.</summary>
        private static Material EnsureSignalLampMaterial()
        {
            string path = $"{MaterialDirectory}/SignalLamp.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("CityX/SignalLamp"));
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        private static Material EnsureSnowfallMaterial()
        {
            string path = $"{MaterialDirectory}/Snowfall.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("CityX/Snowfall"));
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        /// <summary>A print in the snow: multiplied onto what is under it, so it reads dark by day and by night (View/Weather/SnowTracks.cs gives it its shape).</summary>
        private static Material EnsureSnowPrintMaterial()
        {
            string path = $"{MaterialDirectory}/SnowPrint.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetFloat("_Surface", 1.0f);
            material.SetFloat("_Blend", 3.0f);                // multiply
            material.SetFloat("_ZWrite", 0.0f);
            material.SetFloat("_Cull", 0.0f);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.EnableKeyword("_ALPHAMODULATE_ON");
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.DstColor);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            material.SetInt("_SrcBlendAlpha", (int)UnityEngine.Rendering.BlendMode.Zero);
            material.SetInt("_DstBlendAlpha", (int)UnityEngine.Rendering.BlendMode.One);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material EnsureRainMaterial()
        {
            string path = $"{MaterialDirectory}/Raindrop.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shader == null)
                {
                    shader = Shader.Find("Universal Render Pipeline/Unlit");
                }
                if (shader == null)
                {
                    Debug.LogError("CityX: no URP unlit shader -- rain will render magenta.");
                    return null;
                }
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetFloat("_Surface", 1.0f);              // transparent
            material.SetFloat("_Blend", 0.0f);                // alpha
            material.SetFloat("_ZWrite", 0.0f);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetColor("_BaseColor", RainEffect.DropColour);
            material.color = RainEffect.DropColour;
            // A soft vertical streak, not a flat solid-alpha rectangle --
            // Requested ("make it look reallllly good"). Without this the
            // stretched quad has hard rectangular edges and reads as a
            // little grey bar falling rather than as a drop of rain.
            Texture2D streak = EnsureRainStreakTexture();
            material.SetTexture("_BaseMap", streak);
            material.mainTexture = streak;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// A soft vertical gradient -- bright along the centre of the
        /// stretch, fading to nothing at both ends and at the side edges.
        /// Same Texture2D/EncodeToPNG/AssetDatabase.ImportAsset technique
        /// FlamethrowerBuilder.BuildParticleTexture already establishes for
        /// a radial dot, adapted here for an elongated streak instead, built
        /// fresh rather than shared cross-assembly since this file already
        /// builds its own rain material independently.
        /// </summary>
        private static Texture2D EnsureRainStreakTexture()
        {
            string path = $"{MaterialDirectory}/RaindropStreak.png";
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
            {
                return existing;
            }

            const int width = 16;
            const int height = 64;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float t = (y + 0.5f) / height;
                // 1 at the centre, 0 at both ends -- a softer taper than
                // linear so the streak keeps most of its length looking
                // solid rather than fading immediately off both tips.
                float lengthFade = Mathf.Clamp01(1.0f - Mathf.Pow(Mathf.Abs(t - 0.5f) * 2.0f, 2.2f));
                for (int x = 0; x < width; x++)
                {
                    float xt = (x + 0.5f) / width;
                    // A flat-topped profile across the width: a drop is only a
                    // couple of centimetres wide, and a peaked one leaves so
                    // little bright core that it is sub-pixel at any distance.
                    float widthFade = Mathf.Clamp01(1.0f - Mathf.Pow(Mathf.Abs(xt - 0.5f) * 2.0f, 4.0f));
                    pixels[y * width + x] = new Color(1.0f, 1.0f, 1.0f, lengthFade * widthFade);
                }
            }
            return SaveGeneratedTexture(pixels, width, height, path);
        }

        /// <summary>A soft radial dot -- the same shape a splash burst needs, just its own asset from the rain streak.</summary>
        private static Texture2D EnsureSplashTexture()
        {
            string path = $"{MaterialDirectory}/Splash.png";
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
            {
                return existing;
            }

            const int size = 32;
            var pixels = new Color32[size * size];
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float maxDist = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) / maxDist;
                    float alpha = Mathf.Pow(Mathf.Clamp01(1.0f - dist), 1.6f);
                    pixels[y * size + x] = new Color(1.0f, 1.0f, 1.0f, alpha);
                }
            }
            return SaveGeneratedTexture(pixels, size, size, path);
        }

        /// <summary>Shared write-to-disk/import step for EnsureRainStreakTexture/EnsureSplashTexture.</summary>
        private static Texture2D SaveGeneratedTexture(Color32[] pixels, int width, int height, string assetPath)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            byte[] png = texture.EncodeToPNG();
            Object.DestroyImmediate(texture);

            string directory = Path.GetDirectoryName(assetPath);
            if (!AssetDatabase.IsValidFolder(directory))
            {
                Directory.CreateDirectory(Path.Combine(Directory.GetParent(Application.dataPath).FullName, directory));
            }
            File.WriteAllBytes(
                Path.Combine(Directory.GetParent(Application.dataPath).FullName, assetPath), png);
            AssetDatabase.ImportAsset(assetPath);

            var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        /// <summary>The ground-splash burst material -- same unlit/transparent recipe as EnsureRainMaterial, its own texture and colour.</summary>
        private static Material EnsureSplashMaterial()
        {
            string path = $"{MaterialDirectory}/Splash.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shader == null)
                {
                    shader = Shader.Find("Universal Render Pipeline/Unlit");
                }
                if (shader == null)
                {
                    Debug.LogError("CityX: no URP unlit shader -- splashes will render magenta.");
                    return null;
                }
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetFloat("_Surface", 1.0f);
            material.SetFloat("_Blend", 0.0f);
            material.SetFloat("_ZWrite", 0.0f);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetColor("_BaseColor", RainEffect.SplashColour);
            material.color = RainEffect.SplashColour;
            Texture2D dot = EnsureSplashTexture();
            material.SetTexture("_BaseMap", dot);
            material.mainTexture = dot;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// A thin soft ring, bright along one radius and fading either side:
        /// the shape of a ripple spreading on standing water. 64px is plenty
        /// for something a metre wide and gone in under a second.
        /// </summary>
        private static Texture2D EnsureRippleTexture()
        {
            string path = $"{MaterialDirectory}/Ripple.png";
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
            {
                return existing;
            }

            const int size = 64;
            var pixels = new Color32[size * size];
            Vector2 centre = new Vector2(size * 0.5f, size * 0.5f);
            float maxDistance = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), centre) / maxDistance;
                    // A gaussian ring at 0.78 of the radius, with the very rim
                    // faded out so it never shows the quad's own edge.
                    float ring = Mathf.Exp(-Mathf.Pow((d - 0.78f) / 0.13f, 2.0f));
                    float rim = Mathf.Clamp01((1.0f - d) / 0.12f);
                    pixels[y * size + x] = new Color(1.0f, 1.0f, 1.0f, ring * rim);
                }
            }
            return SaveGeneratedTexture(pixels, size, size, path);
        }

        /// <summary>The ripple ring material -- the same unlit/transparent recipe as the splash, its own ring texture, white so the particle colour tints it.</summary>
        private static Material EnsureRippleMaterial()
        {
            string path = $"{MaterialDirectory}/Ripple.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shader == null)
                {
                    shader = Shader.Find("Universal Render Pipeline/Unlit");
                }
                if (shader == null)
                {
                    Debug.LogError("CityX: no URP unlit shader -- ripples will render magenta.");
                    return null;
                }
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetFloat("_Surface", 1.0f);
            material.SetFloat("_Blend", 0.0f);
            material.SetFloat("_ZWrite", 0.0f);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetColor("_BaseColor", Color.white);
            material.color = Color.white;
            Texture2D ring = EnsureRippleTexture();
            material.SetTexture("_BaseMap", ring);
            material.mainTexture = ring;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>The water's material (CityX/Water: its colours and ripples are the shader's defaults, tuned there).</summary>
        private static Material EnsureWaterMaterial()
        {
            string path = $"{MaterialDirectory}/Water.mat";
            Shader shader = Shader.Find("CityX/Water");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            // Back to the shader's own values every build: the tuning lives in one place, the shader.
            material.CopyPropertiesFromMaterial(new Material(shader));
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// The sewers' water: the water's shader, murky (a grey-green scum on it, the floor gone under a few hands of it, no veins of sunlight)
        /// and lit only by what shines under the ground. Its numbers live here, as the clear water's live in the shader.
        /// </summary>
        private static Material EnsureSewerWaterMaterial()
        {
            string path = $"{MaterialDirectory}/SewerWater.mat";
            Shader shader = Shader.Find("CityX/Water");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.CopyPropertiesFromMaterial(new Material(shader));
            material.SetColor("_ShallowTint", new Color(0.50f, 0.54f, 0.42f));
            material.SetColor("_DeepColor", new Color(0.24f, 0.25f, 0.18f));
            material.SetFloat("_DeepAt", 0.45f);
            material.SetColor("_FoamColor", new Color(0.34f, 0.33f, 0.26f));
            material.SetFloat("_FoamWidth", 0.06f);
            material.SetFloat("_Caustics", 0.0f);
            material.SetFloat("_Reflection", 0.3f);
            material.SetFloat("_RippleScale", 1.7f);
            material.SetFloat("_RippleStrength", 0.35f);
            material.SetFloat("_Drift", 0.06f);
            material.SetFloat("_Buried", 1.0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// The glowing face of a lit room's light fitting: opaque URP Unlit, its colour set per room above 1 (CityStreamer.AddRoomLights) so it reads
        /// as a lamp and blooms a little. No texture.
        /// </summary>
        /// <summary>The mirrors' glass (Shaders/CityXMirror.shader): what it shows is MirrorView's.</summary>
        private static Material EnsureMirrorMaterial()
        {
            string path = $"{MaterialDirectory}/Mirror.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("CityX/Mirror");
                if (shader == null)
                {
                    Debug.LogError("CityX: no CityX/Mirror shader -- mirrors will not be drawn.");
                    return null;
                }
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        private static Material EnsureRoomGlowMaterial()
        {
            string path = $"{MaterialDirectory}/RoomGlow.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null)
                {
                    Debug.LogError("CityX: no URP unlit shader -- room lights will render magenta.");
                    return null;
                }
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", Color.white);
            material.enableInstancing = false;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>A lit room's window veil (Shaders/CityXWindowLight.shader; CityStreamer sets each room's colour on it).</summary>
        private static Material EnsureWindowLightMaterial()
        {
            string path = $"{MaterialDirectory}/WindowLight.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("CityX/WindowLight");
            if (shader == null)
            {
                Debug.LogError("CityX: CityX/WindowLight shader missing -- lit rooms will have no window light.");
                return null;
            }
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetColor("_BaseColor", Color.white);
            material.enableInstancing = false;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// Road paint: LIT, like the road under it. It was unlit (a flat colour at full strength whatever the light), so at night every crossing
        /// glowed white in a dark street (2026-10-09 lighting pass). A material that existed as unlit is switched over.
        /// </summary>
        private static Material EnsureMarkingMaterial(string name, Color colour)
        {
            string path = $"{MaterialDirectory}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = CityX.Core.LitShader.Find();
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            if (material.shader != shader)
            {
                material.shader = shader;
            }
            material.SetColor("_BaseColor", colour);
            material.color = colour;
            material.SetFloat("_Smoothness", 0.3f);
            material.SetFloat("_Metallic", 0.0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>A plain lit colour, for a prop with no texture of its own.</summary>
        private static Material EnsureLitMaterial(string name, Color colour)
        {
            string path = $"{MaterialDirectory}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = CityX.Core.LitShader.Find();
                if (shader == null)
                {
                    Debug.LogError("CityX: URP Lit shader not found -- is the Universal Render " +
                                   "Pipeline asset assigned in Graphics settings?");
                    shader = Shader.Find("Standard");
                }
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_BaseMap", null);
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_Smoothness", 0.25f);
            material.SetFloat("_Metallic", 0.0f);
            material.EnableKeyword(SnowKeyword);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// One of the glass sounds, copied over from Godot's own
        /// weapons/assets/audio. Missing means silence rather than a failure --
        /// the same way a missing punch sample behaves.
        /// </summary>
        private static AudioClip LoadClip(string name)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(
                $"Assets/CityX/View/Audio/{name}.mp3");
            if (clip == null)
            {
                Debug.LogWarning($"CityX: {name}.mp3 missing -- glass will break silently.");
            }
            return clip;
        }

        /// <summary>
        /// Window glass, in two flavours: one with a light behind it and one
        /// without.
        ///
        /// TWO MATERIALS RATHER THAN ONE WITH A VERTEX COLOUR. Whether a
        /// particular window is lit is a per-pane fact, and the cheap ways to
        /// get a per-pane fact into a shader all cost something on every vertex
        /// in the city. Two submeshes cost nothing per vertex and let
        /// DayNightCycle bring every lit window up at dusk by touching one
        /// material.
        ///
        /// CULL OFF, because a pane fills a real hole through a real wall and
        /// is therefore seen from inside as often as from the street. The
        /// alternative is two quads per window, which is the same triangles
        /// again for something one flag does.
        /// </summary>
        private static Material EnsureGlassMaterial(string name, bool lit, bool cracked = false)
        {
            string path = $"{MaterialDirectory}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = CityX.Core.LitShader.Find();
                if (shader == null)
                {
                    Debug.LogError("CityX: URP Lit shader not found -- is the Universal Render " +
                                   "Pipeline asset assigned in Graphics settings?");
                    shader = Shader.Find("Standard");
                }
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            // Intact glass (dark and lit) is the glass shader: tint per building, a kind of light per window, blinds. Cracked glass stays
            // plain frosted Lit, so a window somebody has hit reads as damaged against its neighbours.
            if (!cracked)
            {
                Shader glass = Shader.Find("CityX/Glass");
                if (glass == null)
                {
                    Debug.LogError("CityX: shader CityX/Glass not found -- did it fail to compile?");
                }
                else
                {
                    material.shader = glass;
                    material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                    material.SetColor("_BaseColor", new Color(0.055f, 0.062f, 0.075f, 0.72f));
                    material.SetFloat("_Smoothness", 0.86f);
                    // Black; DayNightCycle raises it as the light goes, so the windows come on at dusk.
                    material.SetColor("_EmissionColor", Color.black);
                    EditorUtility.SetDirty(material);
                    return material;
                }
            }

            // Transparent, and dark rather than clear: city glass at a distance
            // reads as a dark reflective slot, not as an open hole. Fully clear
            // glass would make every building look like it had no windows at
            // all, which is where this started.
            material.SetFloat("_Surface", 1.0f);              // transparent
            material.SetFloat("_Blend", 0.0f);                // alpha
            material.SetFloat("_ZWrite", 0.0f);
            material.SetFloat("_Cull", 0.0f);                 // both sides
            material.SetFloat("_AlphaClip", 0.0f);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHATEST_ON");
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);

            material.SetTexture("_BaseMap", null);
            // Cracked glass goes pale and rough rather than dark and sharp: a
            // window somebody has put a fist through frosts over, and it has to
            // read as damaged from across the street or the first hit will look
            // like it did nothing.
            material.SetColor("_BaseColor", cracked
                ? new Color(0.72f, 0.78f, 0.80f, 0.45f)
                : new Color(0.055f, 0.062f, 0.075f, 0.72f));
            material.SetFloat("_Smoothness", cracked ? 0.18f : 0.86f);
            material.SetFloat("_Metallic", 0.0f);

            if (lit)
            {
                // Colour left black; DayNightCycle raises it as the light goes,
                // so the windows come on at dusk rather than glowing all
                // afternoon. Same arrangement the facade emission map had.
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// One-off cleanup of BulletHoleCrack.png. Bug report: "the bullet holes have a visible square
        /// around them due to the image i used."
        ///
        /// Measured directly (a rendered pane WITH the decal against the identical pane without it, pixel-
        /// diffed): the difference was not a hard rectangle from a shader or compression problem -- those stayed
        /// nearly identical whether the texture was compressed or not, alpha-clipped or not. The image itself
        /// has a scattered, low-level alpha NOISE FLOOR across almost the entire 1024x856 canvas (a real
        /// measured sample: only 0.16% of pixels were exactly alpha=0 at the far corners, and non-zero alpha
        /// pixels appear as far as 2px from every edge) -- not confined to the crack's own radiating lines.
        /// Composited onto glass at the decal's real size (34x28cm on a much smaller pane), that faint,
        /// widely-spread grain reads as a soft, roughly rectangular tint rather than individual specks.
        ///
        /// THE FIX IS TO THE ASSET, NOT THE SHADER: keep only the crack's own connected shape and zero every
        /// other pixel's alpha. A real fracture radiates as ONE connected pattern from the impact point, so
        /// anything that does not touch that shape is capture noise/artifact, not intended crack detail --
        /// dilating the candidate mask by a couple of pixels before labelling (then intersecting back with the
        /// real mask) bridges ordinary anti-aliasing gaps in thin crack lines without pulling in anything that
        /// was not already part of the shape.
        /// </summary>
        [MenuItem("CityX/Clean Bullet Hole Decal Texture")]
        public static void CleanBulletHoleDecalTexture()
        {
            const string texturePath = "Assets/CityX/View/Textures/BulletHoleCrack.png";
            const byte AlphaFloor = 24;      // ~9%: comfortably above the measured noise floor, comfortably below the crack's own body
            const int DilateRadius = 2;      // bridges anti-aliasing gaps in thin crack lines for CONNECTIVITY only

            var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"CityX: {texturePath} missing -- nothing to clean.");
                return;
            }

            bool wasReadable = importer.isReadable;
            importer.isReadable = true;
            importer.SaveAndReimport();

            Texture2D source = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            int width = source.width, height = source.height;
            Color32[] pixels = source.GetPixels32();   // row 0 is the BOTTOM of the image, same convention throughout

            var candidate = new bool[width * height];
            int candidates = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a > AlphaFloor)
                {
                    candidate[i] = true;
                    candidates++;
                }
            }

            // Dilate the candidate mask so a thin line's own anti-aliased single-pixel gaps do not split it into
            // several components -- used only to decide what is CONNECTED, not which pixels survive.
            var dilated = (bool[])candidate.Clone();
            for (int pass = 0; pass < DilateRadius; pass++)
            {
                var next = (bool[])dilated.Clone();
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        int i = y * width + x;
                        if (dilated[i])
                        {
                            continue;
                        }
                        for (int dy = -1; dy <= 1 && !next[i]; dy++)
                        {
                            int ny = y + dy;
                            if (ny < 0 || ny >= height) continue;
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int nx = x + dx;
                                if (nx < 0 || nx >= width) continue;
                                if (dilated[ny * width + nx]) { next[i] = true; break; }
                            }
                        }
                    }
                }
                dilated = next;
            }

            // Label connected components of the DILATED mask (8-connectivity, flood fill via an explicit queue --
            // ~876k pixels is nowhere near enough to need anything cleverer).
            var label = new int[width * height];
            int biggestLabel = -1, biggestSize = 0, nextLabel = 0;
            var queue = new Queue<int>();
            for (int start = 0; start < dilated.Length; start++)
            {
                if (!dilated[start] || label[start] != 0)
                {
                    continue;
                }
                nextLabel++;
                int size = 0;
                queue.Enqueue(start);
                label[start] = nextLabel;
                while (queue.Count > 0)
                {
                    int i = queue.Dequeue();
                    size++;
                    int x = i % width, y = i / width;
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int ny = y + dy;
                        if (ny < 0 || ny >= height) continue;
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx;
                            if (nx < 0 || nx >= width) continue;
                            int ni = ny * width + nx;
                            if (dilated[ni] && label[ni] == 0)
                            {
                                label[ni] = nextLabel;
                                queue.Enqueue(ni);
                            }
                        }
                    }
                }
                if (size > biggestSize)
                {
                    biggestSize = size;
                    biggestLabel = nextLabel;
                }
            }

            int cleared = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                // A pixel survives only if it was a real candidate itself (never promote a dilated-only pixel)
                // AND its component (found via the dilated mask) is the biggest one in the image.
                bool keep = candidate[i] && label[i] == biggestLabel;
                byte alpha = keep ? pixels[i].a : (byte)0;
                if (alpha == 0)
                {
                    if (pixels[i].a != 0)
                    {
                        cleared++;
                    }
                    pixels[i] = new Color32(0, 0, 0, 0);
                    continue;
                }

                // PREMULTIPLIED: RGB scaled by this pixel's own alpha. Without this, anything that reads the
                // colour channel WITHOUT going through the alpha-blend stage -- an emissive pass sampling this
                // same texture so the decal stays visible at night, see EnsureCrackDecalMaterial -- sees the
                // crack graphic's own solid white fill regardless of alpha and lights the WHOLE quad, which is
                // exactly the visible-square regression this asset used to (still) have once emission was added.
                float a = alpha / 255.0f;
                pixels[i] = new Color32((byte)(pixels[i].r * a), (byte)(pixels[i].g * a), (byte)(pixels[i].b * a), alpha);
            }

            var cleaned = new Texture2D(width, height, TextureFormat.RGBA32, false);
            cleaned.SetPixels32(pixels);
            cleaned.Apply();
            File.WriteAllBytes(Path.GetFullPath(texturePath), cleaned.EncodeToPNG());
            Object.DestroyImmediate(cleaned);

            AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceUpdate);
            importer.isReadable = wasReadable;
            importer.SaveAndReimport();

            Debug.Log($"CityX: cleaned {texturePath} -- kept the largest connected shape ({biggestSize} px, " +
                      $"{biggestSize * 100.0f / candidates:0.0}% of {candidates} candidate pixels), cleared {cleared} stray pixels.");
        }

        /// <summary>
        /// The real crack-texture decal a shot's own impact point gets --
        /// Requested: replacing the plain square hole with the user's own
        /// reference PNG (radial cracks with a real see-through centre),
        /// checked into Assets/CityX/View/Textures/BulletHoleCrack.png
        /// rather than procedurally generated like every other texture in
        /// this file -- a hand-authored photo reference has no "regenerate
        /// from code" equivalent the way a tiling facade pattern does.
        ///
        /// SAME TRANSPARENT BLEND SETTINGS AS EnsureGlassMaterial, because
        /// this decal sits directly on top of that same Cracked glass and
        /// has to composite over it the same way. White base colour so the
        /// texture's own colours/alpha show through unmodified.
        /// </summary>
        private static Material EnsureCrackDecalMaterial()
        {
            const string texturePath = "Assets/CityX/View/Textures/BulletHoleCrack.png";
            string path = $"{MaterialDirectory}/BulletHoleDecal.mat";

            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null)
            {
                Debug.LogError($"CityX: {texturePath} missing -- bullet holes will show as blank quads.");
            }
            else if (AssetImporter.GetAtPath(texturePath) is TextureImporter importer)
            {
                // CLAMP, NOT REPEAT -- this quad shows the WHOLE image once,
                // never tiled, and Repeat would smear the crack's own edge
                // pixels across the opposite side under any filtering.
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;

                // Uncompressed, and alpha-clipped below -- belt and braces against any residual softness in the
                // image (compression or a future re-export) ever blending a faint tint instead of being fully
                // discarded. Measured to make no visible difference on their own (see the doc comment above),
                // but they cost nothing and rule the texture itself back out for certain.
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            Shader lit = CityX.Core.LitShader.Find();
            if (lit == null)
            {
                Debug.LogError("CityX: URP Lit shader not found -- is the Universal Render " +
                               "Pipeline asset assigned in Graphics settings?");
                lit = Shader.Find("Standard");
            }

            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null && material.shader != lit)
            {
                // An asset from a previous, briefly-tried Unlit version of this material: Unity does not carry
                // properties across a shader swap, so it is reset below exactly as if newly created.
                material.shader = lit;
            }
            if (material == null)
            {
                material = new Material(lit);
                AssetDatabase.CreateAsset(material, path);
            }

            // THE SAME TRANSPARENCY RECIPE AS THE WORKING GLASS MATERIALS (CityGlassLit/Dark/Cracked), COPIED
            // VERBATIM RATHER THAN WORKED OUT BY HAND. This decal's own first attempt at "Alpha" transparency
            // used the textbook SrcAlpha/OneMinusSrcAlpha blend factors, which is wrong for THIS shader: measured
            // directly (dumping the .mat after a rebuild), _DstBlend came back as 10, not the 6 the call asked
            // for -- this URP version's own Lit shader validates its blend state against its OWN premultiplied-
            // alpha convention (_ALPHAPREMULTIPLY_ON, SrcBlend=One) and silently corrects a mismatched DstBlend,
            // which is what made the "transparent" background of the quad render as a solid, plainly visible
            // rectangle instead of see-through. Every other transparent material already shipped in this project
            // uses this exact combination and renders correctly; this is that same combination.
            material.SetFloat("_Surface", 1.0f);              // transparent
            material.SetFloat("_Blend", 0.0f);                // alpha
            material.SetFloat("_AlphaClip", 0.0f);
            material.SetFloat("_ZWrite", 0.0f);
            material.SetFloat("_Cull", 0.0f);                 // both sides -- seen from inside the building too
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            material.DisableKeyword("_ALPHATEST_ON");
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            material.SetInt("_DstBlend", 10);

            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.0f);
            material.SetFloat("_Metallic", 0.0f);

            // EMISSIVE -- THE ACTUAL FIX FOR THE REPORT. Found by rendering the same pane by day and by night:
            // by day this lit decal (plain white crack lines) was bright enough against the glass to hide the
            // plain rectangle cut into the mesh underneath it (AddPaneWithHoles' own real geometric opening,
            // sized off this texture's own centre -- see its own doc comment); by night, with little ambient
            // light left to catch, the same lit material went almost black, and what remained visible was that
            // bare rectangle -- a flat, hard-edged square, exactly what was reported. A crack decal is a sticker
            // on the glass, not a surface that should darken with the room around it: emission keeps it reading
            // the same crack pattern at a fixed brightness whatever the time of day, so the rectangle underneath
            // is never left uncovered.
            material.SetTexture("_EmissionMap", texture);
            material.SetColor("_EmissionColor", Color.white);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>On the city's own CityX/Lit materials: they take snow (CityXSnow.hlsl). The same shader on a body does not.</summary>
        private const string SnowKeyword = "_CITYX_SNOW";

        private static Material EnsureMaterial(string name, string textureName,
            float metresPerTile, float smoothness)
        {
            string path = $"{MaterialDirectory}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material == null)
            {
                Shader shader = CityX.Core.LitShader.Find();
                if (shader == null)
                {
                    // Naming the cause matters here: a missing URP shader means
                    // the render pipeline is not set up, and the symptom would
                    // otherwise be a city rendered in flat magenta.
                    Debug.LogError("CityX: URP Lit shader not found -- is the Universal Render Pipeline " +
                                   "asset assigned in Graphics settings?");
                    shader = Shader.Find("Standard");
                }
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            string textureDirectory = "Assets/CityX/View/Textures";
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{textureDirectory}/{textureName}.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{textureDirectory}/{textureName}Normal.png");

            if (albedo == null)
            {
                Debug.LogError($"CityX: texture {textureName} missing -- run CityX/Rebuild City Textures.");
            }

            float tiling = 1.0f / metresPerTile;
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BaseMap", albedo);
            material.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", 0.0f);
            material.EnableKeyword(SnowKeyword);

            if (normal != null)
            {
                material.EnableKeyword("_NORMALMAP");
                material.SetTexture("_BumpMap", normal);
                material.SetTextureScale("_BumpMap", new Vector2(tiling, tiling));
                material.SetFloat("_BumpScale", 1.0f);
            }

            // Lit windows, if this surface has any. The COLOUR is left black
            // here and driven by DayNightCycle, so the windows come on at dusk
            // rather than glowing through the afternoon.
            var emission = AssetDatabase.LoadAssetAtPath<Texture2D>(
                $"{textureDirectory}/{textureName}Emission.png");
            if (emission != null)
            {
                material.EnableKeyword("_EMISSION");
                material.SetTexture("_EmissionMap", emission);
                material.SetTextureScale("_EmissionMap", new Vector2(tiling, tiling));
                material.SetColor("_EmissionColor", Color.black);
                material.globalIlluminationFlags =
                    MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                // TURNED OFF EXPLICITLY, NOT JUST LEFT ALONE. A material asset
                // remembers: the facade carried an emission map once, and the
                // day/night cycle wrote a night-time glow into its colour.
                // Deleting the map stopped anything SETTING that value but did
                // nothing about the value already saved in the file -- and with
                // no map to multiply against, a leftover 2.4 stopped lighting
                // the window pixels and started lighting every wall in the
                // city. Which is exactly what it did: the whole skyline came
                // back pure white.
                material.DisableKeyword("_EMISSION");
                material.SetTexture("_EmissionMap", null);
                material.SetColor("_EmissionColor", Color.black);
                material.globalIlluminationFlags =
                    MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }

            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
