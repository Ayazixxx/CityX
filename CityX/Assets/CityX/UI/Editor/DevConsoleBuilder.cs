using CityX.Character;
using CityX.UI;
using CityX.View;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CityX.UIEditor
{
    /// <summary>
    /// Builds the dev console into the open scene.
    ///
    /// STRAIGHT INTO THE SCENE RATHER THAN A PREFAB, unlike the HUD. The
    /// console is wired to half a dozen things that only exist in a scene --
    /// the rain, the clock, the free camera, the body -- so a prefab of it
    /// would be a prefab of empty slots that somebody has to fill in by hand
    /// every time, which is exactly the class of mistake the capture rig has
    /// already been caught by twice.
    /// </summary>
    public static class DevConsoleBuilder
    {
        private static readonly Vector2 DesignResolution = new Vector2(1152.0f, 648.0f);
        private static readonly Color PanelInk = new Color(0.04f, 0.05f, 0.07f, 0.88f);
        private static readonly Color FieldInk = new Color(0.10f, 0.12f, 0.16f, 0.95f);
        private static readonly Color Ink = new Color(0.82f, 0.86f, 0.92f, 1.0f);

        /// <summary>
        /// <paramref name="radioPrefab"/> and <paramref name="mustangPrefab"/> are handed in rather than built here: building them needs the
        /// View and Vehicles editor assemblies. Items need no prefab here: /spawn puts down the player inventory's own.
        /// </summary>
        public static DevConsoleView AddToScene(PlayerVitals vitals, RainEffect rain, DayNightCycle cycle, FlyCamera fly,
            GameObject radioPrefab, GameObject mustangPrefab, PlayerInputReader inputReader, ThirdPersonCamera orbitCamera)
        {
            var root = new GameObject("DevConsole", typeof(RectTransform));
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Above the HUD, which sorts at 40. A console you cannot read
            // because the health bar is drawn over it is not a console.
            canvas.sortingOrder = 60;

            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = DesignResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            DevConsoleView view = root.AddComponent<DevConsoleView>();

            var panel = new GameObject("Panel", typeof(RectTransform));
            var panelRect = (RectTransform)panel.transform;
            panelRect.SetParent(root.transform, false);
            panelRect.anchorMin = new Vector2(0.0f, 1.0f);
            panelRect.anchorMax = new Vector2(1.0f, 1.0f);
            panelRect.pivot = new Vector2(0.5f, 1.0f);
            panelRect.offsetMin = new Vector2(12.0f, -260.0f);
            panelRect.offsetMax = new Vector2(-12.0f, -12.0f);
            panel.AddComponent<Image>().color = PanelInk;

            Text output = MakeText(panel.transform, "Output", 14);
            var outputRect = (RectTransform)output.transform;
            outputRect.anchorMin = Vector2.zero;
            outputRect.anchorMax = Vector2.one;
            outputRect.offsetMin = new Vector2(10.0f, 42.0f);
            outputRect.offsetMax = new Vector2(-10.0f, -8.0f);
            output.alignment = TextAnchor.LowerLeft;
            output.text = "`  to close.   /help  for the list.";

            var field = new GameObject("Input", typeof(RectTransform));
            var fieldRect = (RectTransform)field.transform;
            fieldRect.SetParent(panel.transform, false);
            fieldRect.anchorMin = new Vector2(0.0f, 0.0f);
            fieldRect.anchorMax = new Vector2(1.0f, 0.0f);
            fieldRect.pivot = new Vector2(0.5f, 0.0f);
            fieldRect.offsetMin = new Vector2(10.0f, 8.0f);
            fieldRect.offsetMax = new Vector2(-10.0f, 34.0f);
            field.AddComponent<Image>().color = FieldInk;

            InputField input = field.AddComponent<InputField>();
            Text typed = MakeText(field.transform, "Text", 15);
            var typedRect = (RectTransform)typed.transform;
            typedRect.anchorMin = Vector2.zero;
            typedRect.anchorMax = Vector2.one;
            typedRect.offsetMin = new Vector2(8.0f, 2.0f);
            typedRect.offsetMax = new Vector2(-8.0f, -2.0f);
            typed.alignment = TextAnchor.MiddleLeft;
            typed.supportRichText = false;
            input.textComponent = typed;

            view.Panel = panel;
            view.Input = input;
            view.Output = output;
            view.Vitals = vitals;
            view.Rain = rain;
            view.Cycle = cycle;
            view.Fly = fly;
            view.CivilianPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/CityX/Character/Civilian.prefab");
            view.FlyingNpcPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/CityX/Character/FlyingNpc.prefab");
            view.ShootaPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Shoota.prefab");
            view.SwordsmanPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Swordsman.prefab");
            view.CrazyGuyPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/CrazyGuy.prefab");
            view.SquirrelBoyPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(CityX.WeaponsEditor.SquirrelBoyBuilder.PrefabPath);
            view.PlastivorePrefabs = System.Array.ConvertAll(CityX.Character.PlastivoreKinds.All, kind =>
                UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(CityX.WeaponsEditor.PlastivoreBuilder.PrefabPath(kind)));
            view.HoboPrefabs = System.Array.ConvertAll(CityX.Character.HoboKinds.All, kind =>
            {
                int at = System.Array.IndexOf(CityX.Character.HoboKinds.All, kind);
                return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                    CityX.WeaponsEditor.HoboBuilder.PrefabPath(at / CityX.Character.HoboKinds.Weapons.Length, at % CityX.Character.HoboKinds.Weapons.Length));
            });
            view.WraithPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Wraith.prefab");
            view.GiantPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Giant.prefab");
            view.CrimsonClawPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/CityX/Character/CrimsonClaw.prefab");
            view.RadioPrefab = radioPrefab;
            view.MustangPrefab = mustangPrefab;
            view.InputReader = inputReader;
            view.OrbitCamera = orbitCamera;
            view.Swing = inputReader != null ? inputReader.GetComponent<GrappleSwing>() : null;

            UiKit.EnsureEventSystem();
            return view;
        }

        private static Text MakeText(Transform parent, string name, int size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Text text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.color = Ink;
            text.raycastTarget = false;
            return text;
        }
    }
}
