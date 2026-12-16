using System.IO;
using LucidNightmares.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace LucidNightmares.EditorTools
{
    /// <summary>
    /// Builds the starting scenes from code. A scene is only created when missing,
    /// so changes made to it in the editor are kept.
    /// </summary>
    public static class SceneBuilder
    {
        private const string SceneFolder = "Assets/_Game/Scenes";
        public const string DuelScene = SceneFolder + "/Duel.unity";
        public const string DayScene = SceneFolder + "/DayTest.unity";

        [MenuItem("Lucid Nightmares/Create Missing Scenes")]
        public static void Build()
        {
            Directory.CreateDirectory(SceneFolder);
            if (!File.Exists(DuelScene)) BuildDuel();
            if (!File.Exists(DayScene)) BuildDay();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(DuelScene, true),
                new EditorBuildSettingsScene(DayScene, true)
            };
            AssetDatabase.SaveAssets();
        }

        private static Camera AddCamera(float size)
        {
            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = size;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(12, 8, 20, 255);
            camera.transform.position = new Vector3(0, 0, -10);
            camera.gameObject.AddComponent<AudioListener>();
            return camera;
        }

        private static PanelSettings Panel()
        {
            const string path = "Assets/_Game/UI/GamePanel.asset";
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            if (panel != null) return panel;

            panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/_Game/UI/LucidTheme.tss");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.match = 0.5f;
            AssetDatabase.CreateAsset(panel, path);
            return panel;
        }

        private static void BuildDuel()
        {
            var cardBack = PlaceholderArt.CardBack();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var panel = Panel();
            AddCamera(5);

            var screen = new GameObject("Duel Screen");
            screen.SetActive(false);
            screen.AddComponent<UIDocument>().panelSettings = panel;
            var duel = screen.AddComponent<DuelScreen>();
            duel.playerDeck = AssetDatabase.LoadAssetAtPath<DeckAsset>("Assets/_Game/Data/Decks/starter.asset");
            duel.enemyDeck = AssetDatabase.LoadAssetAtPath<DeckAsset>("Assets/_Game/Data/Decks/limbo_fiends.asset");
            duel.styles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/_Game/UI/Duel.uss");
            duel.cardBack = cardBack;
            screen.SetActive(true);

            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), DuelScene);
        }

        /// <summary>Replaces the test rooms with a freshly built copy, discarding edits to that scene.</summary>
        [MenuItem("Lucid Nightmares/Rebuild Test Rooms")]
        public static void RebuildDay()
        {
            BuildDay();
            AssetDatabase.SaveAssets();
        }

        private static void BuildDay()
        {
            var floor = PlaceholderArt.Tile("floor", new Color32(84, 66, 74, 255), new Color32(62, 48, 58, 255));
            var wall = PlaceholderArt.Tile("wall", new Color32(46, 40, 66, 255), new Color32(96, 86, 128, 255));
            var player = PlaceholderArt.Character("player", new Color32(70, 120, 170, 255));
            var npc = PlaceholderArt.Character("test_character", new Color32(150, 110, 60, 255));
            var portrait = PlaceholderArt.Portrait("test_character", new Color32(150, 110, 60, 255));
            var bed = PlaceholderArt.Block("bed", 48, 64, new Color32(170, 70, 80, 255), new Color32(60, 30, 40, 255));
            var key = PlaceholderArt.Block("key", 16, 16, new Color32(230, 200, 80, 255), new Color32(90, 70, 20, 255));
            var door = PlaceholderArt.Block("door", 32, 48, new Color32(120, 80, 50, 255), new Color32(50, 30, 20, 255));
            var chest = PlaceholderArt.Block("chest", 40, 32, new Color32(130, 90, 60, 255), new Color32(50, 30, 20, 255));
            var story = CompiledStory("Assets/_Game/Dialogue/TestRoom");

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var panel = Panel();
            var camera = AddCamera(4.5f);
            new GameObject("Global Light").AddComponent<Light2D>().lightType = Light2D.LightType.Global;

            Room("Bedroom", floor, wall, Vector2.zero);
            Room("Hallway", floor, wall, new Vector2(20, 0));

            var ui = new GameObject("Dialogue Box");
            ui.SetActive(false);
            ui.AddComponent<UIDocument>().panelSettings = panel;
            var dialogue = ui.AddComponent<DialogueBox>();
            dialogue.story = story;
            dialogue.styles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/_Game/UI/Dialogue.uss");
            dialogue.portraits.Add(new DialogueBox.PortraitEntry { id = "test", sprite = portrait });
            ui.SetActive(true);

            var bedProp = Prop("Bed", bed, new Vector2(-4.5f, 2.5f), true).AddComponent<Examine>();
            bedProp.knot = "bed";

            var character = Prop("Test Character", npc, new Vector2(2.5f, 1.5f), true).AddComponent<Examine>();
            character.knot = "character";
            character.prompt = "Talk";

            var keyProp = Prop("Key", key, new Vector2(-3f, -2.5f), true);
            keyProp.GetComponent<Collider2D>().isTrigger = true;
            var pickup = keyProp.AddComponent<Pickup>();
            pickup.itemId = "test_key";
            pickup.knot = "key";
            pickup.prompt = "Pick up";

            var chestProp = Prop("Chest", chest, new Vector2(23f, 2f), true).AddComponent<Examine>();
            chestProp.knot = "chest";

            var toHallway = Doorway("Door to Hallway", door, new Vector2(5.5f, 0));
            var toBedroom = Doorway("Door to Bedroom", door, new Vector2(14.5f, 0));
            var inHallway = new GameObject("Arrive in Hallway").transform;
            inHallway.position = new Vector3(15.7f, 0, 0);
            var inBedroom = new GameObject("Arrive in Bedroom").transform;
            inBedroom.position = new Vector3(4.3f, 0, 0);
            toHallway.destination = inHallway;
            toHallway.requiredItem = "test_key";
            toHallway.lockedKnot = "locked_door";
            toBedroom.destination = inBedroom;

            var hero = new GameObject("Player") { tag = "Player" };
            var renderer = hero.AddComponent<SpriteRenderer>();
            renderer.sprite = player;
            renderer.sortingOrder = 10;
            var body = hero.AddComponent<Rigidbody2D>();
            body.gravityScale = 0;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var feet = hero.AddComponent<CapsuleCollider2D>();
            feet.direction = CapsuleDirection2D.Horizontal;
            feet.size = new Vector2(0.7f, 0.4f);
            feet.offset = new Vector2(0, -0.5f);
            hero.AddComponent<PlayerController>().actions =
                AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Settings/InputSystem_Actions.inputactions");
            hero.AddComponent<PlayerInteractor>().dialogue = dialogue;

            camera.gameObject.AddComponent<CameraFollow>().target = hero.transform;

            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), DayScene);
        }

        /// <summary>The Ink plugin normally writes the .json itself; this covers a first import from the command line.</summary>
        private static TextAsset CompiledStory(string pathWithoutExtension)
        {
            var json = pathWithoutExtension + ".json";
            if (!File.Exists(json))
            {
                var source = File.ReadAllText(pathWithoutExtension + ".ink");
                File.WriteAllText(json, new Ink.Compiler(source).Compile().ToJson());
                AssetDatabase.ImportAsset(json);
            }
            return AssetDatabase.LoadAssetAtPath<TextAsset>(json);
        }

        private static void Room(string name, Sprite floor, Sprite wall, Vector2 centre)
        {
            Tiled($"{name} Floor", floor, centre, new Vector2(12, 8), -10, false);
            Tiled($"{name} Wall North", wall, centre + new Vector2(0, 4.5f), new Vector2(14, 1), 0, true);
            Tiled($"{name} Wall South", wall, centre + new Vector2(0, -4.5f), new Vector2(14, 1), 0, true);
            Tiled($"{name} Wall West", wall, centre + new Vector2(-6.5f, 0), new Vector2(1, 8), 0, true);
            Tiled($"{name} Wall East", wall, centre + new Vector2(6.5f, 0), new Vector2(1, 8), 0, true);
        }

        private static Door Doorway(string name, Sprite sprite, Vector2 position)
        {
            var prop = Prop(name, sprite, position, true);
            prop.GetComponent<Collider2D>().isTrigger = true;
            var door = prop.AddComponent<Door>();
            door.prompt = "Open";
            return door;
        }

        private static void Tiled(string name, Sprite sprite, Vector2 position, Vector2 size, int order, bool solid)
        {
            var tile = new GameObject(name);
            tile.transform.position = position;
            var renderer = tile.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = size;
            renderer.sortingOrder = order;
            if (solid) tile.AddComponent<BoxCollider2D>().size = size;
        }

        private static GameObject Prop(string name, Sprite sprite, Vector2 position, bool solid)
        {
            var prop = new GameObject(name);
            prop.transform.position = position;
            var renderer = prop.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 5;
            if (solid) prop.AddComponent<BoxCollider2D>().size = sprite.bounds.size;
            return prop;
        }
    }
}
