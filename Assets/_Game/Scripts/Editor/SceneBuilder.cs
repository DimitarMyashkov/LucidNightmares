using System.IO;
using System.Linq;
using LucidNightmares.Duel;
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

        /// <summary>The scenes of the finished game, in the order they go into a build.</summary>
        public static readonly string[] GameScenes =
        {
            SceneFolder + "/MainMenu.unity", DuelScene, SceneFolder + "/DayPrologue.unity",
            SceneFolder + "/DayLimbo.unity", SceneFolder + "/DayGreed.unity", SceneFolder + "/DayDevil.unity",
            SceneFolder + "/Interlude.unity", SceneFolder + "/Ending.unity"
        };

        [MenuItem("Lucid Nightmares/Create Missing Scenes")]
        public static void Build() => Create(false);

        /// <summary>Replaces every game scene with a fresh copy, discarding edits made to them.</summary>
        [MenuItem("Lucid Nightmares/Rebuild All Scenes (discards edits)")]
        public static void RebuildAll() => Create(true);

        private static void Create(bool overwrite)
        {
            Directory.CreateDirectory(SceneFolder);
            bool Wanted(string path) => overwrite || !File.Exists(path);

            if (Wanted(GameScenes[0])) BuildMenu(GameScenes[0]);
            if (Wanted(DuelScene)) BuildDuel();
            if (Wanted(GameScenes[2])) BuildPrologue(GameScenes[2]);
            if (Wanted(GameScenes[3]))
                BuildHome(GameScenes[3], "limbo", "Act I: Limbo", new Color32(84, 66, 74, 255));
            if (Wanted(GameScenes[4]))
                BuildHome(GameScenes[4], "greed", "Act II: Greed", new Color32(92, 80, 46, 255));
            if (Wanted(GameScenes[5]))
                BuildHome(GameScenes[5], "devil", "Finale", new Color32(74, 40, 46, 255));
            if (Wanted(GameScenes[6])) BuildInterlude(GameScenes[6]);
            if (Wanted(GameScenes[7])) BuildEnding(GameScenes[7]);
            if (!File.Exists(DayScene)) BuildDay();

            // The test rooms are listed so the automated tests can load them. Release builds leave them out.
            EditorBuildSettings.scenes = GameScenes.Append(DayScene)
                .Select(path => new EditorBuildSettingsScene(path, true)).ToArray();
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
            // The whole 1920x1080 board stays on screen, whatever the window's shape.
            panel.screenMatchMode = PanelScreenMatchMode.Expand;
            AssetDatabase.CreateAsset(panel, path);
            return panel;
        }

        // ---------------------------------------------------------------- Shared pieces

        private static StyleSheet Style(string name) =>
            AssetDatabase.LoadAssetAtPath<StyleSheet>($"Assets/_Game/UI/{name}.uss");

        private static DeckAsset Deck(string name) =>
            AssetDatabase.LoadAssetAtPath<DeckAsset>($"Assets/_Game/Data/Decks/{name}.asset");

        /// <summary>A UI object, left inactive so its fields can be set before it wakes.</summary>
        private static GameObject Screen(string name, int order)
        {
            var screen = new GameObject(name);
            screen.SetActive(false);
            var document = screen.AddComponent<UIDocument>();
            document.panelSettings = Panel();
            document.sortingOrder = order;
            return screen;
        }

        private static DialogueBox AddDialogue(string storyPath, int order, bool ownKeys)
        {
            var ui = Screen("Dialogue Box", order);
            var dialogue = ui.AddComponent<DialogueBox>();
            dialogue.story = CompiledStory(storyPath);
            dialogue.styles = Style("Dialogue");
            var portrait = PlaceholderArt.Portrait("test_character", new Color32(150, 110, 60, 255));
            dialogue.portraits.Add(new DialogueBox.Picture { id = "test", sprite = portrait });
            var cutscene = PlaceholderArt.Block("cutscene", 240, 135, new Color32(52, 30, 66, 255),
                new Color32(140, 100, 170, 255));
            dialogue.images.Add(new DialogueBox.Picture { id = "placeholder", sprite = cutscene });
            if (ownKeys) ui.AddComponent<DialogueInput>();
            ui.SetActive(true);
            return dialogue;
        }

        private static void AddPauseMenu()
        {
            var ui = Screen("Pause Menu", 30);
            ui.AddComponent<PauseMenu>().styles = Style("Game");
            ui.SetActive(true);
        }

        private static void NewScene(float cameraSize)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AddCamera(cameraSize);
        }

        private static void Save(string path) =>
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), path);

        // ---------------------------------------------------------------- Scenes without rooms

        private static void BuildMenu(string path)
        {
            NewScene(5);
            var ui = Screen("Main Menu", 0);
            ui.AddComponent<MainMenuScreen>().styles = Style("Game");
            ui.SetActive(true);
            Save(path);
        }

        private static void BuildDuel()
        {
            var cardBack = PlaceholderArt.CardBack();
            NewScene(5);

            var ui = Screen("Duel Screen", 0);
            var duel = ui.AddComponent<DuelScreen>();
            duel.playerDeck = Deck("starter");
            duel.enemyDeck = Deck("limbo_fiends");
            duel.styles = Style("Duel");
            duel.cardBack = cardBack;
            duel.extraArt = AssetDatabase.FindAssets("t:CardAsset", new[] { "Assets/_Game/Data/Cards" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<CardAsset>(AssetDatabase.GUIDToAssetPath(guid)))
                .OrderBy(card => card.id).ToList();
            ui.SetActive(true);

            var reward = Screen("Reward", 15);
            reward.SetActive(true);
            var director = new GameObject("Night Director").AddComponent<NightDirector>();
            director.screen = duel;
            director.reward = reward.GetComponent<UIDocument>();
            director.styles = Style("Game");
            director.dialogue = AddDialogue("Assets/_Game/Dialogue/Story", 20, true);
            AddPauseMenu();

            Save(DuelScene);
        }

        private static void BuildInterlude(string path)
        {
            NewScene(5);
            var ui = Screen("Tarot Screen", 0);
            var tarot = ui.AddComponent<TarotScreen>();
            tarot.styles = Style("Game");
            tarot.cardBack = PlaceholderArt.CardBack();
            foreach (var card in Tarot.All)
                tarot.art.Add(new DialogueBox.Picture
                {
                    id = card.Id,
                    sprite = PlaceholderArt.CardArt($"tarot_{card.Id}", new Color32(180, 140, 60, 255))
                });
            ui.SetActive(true);
            AddPauseMenu();
            Save(path);
        }

        private static void BuildEnding(string path)
        {
            NewScene(5);
            var dialogue = AddDialogue("Assets/_Game/Dialogue/Story", 10, true);
            var ui = Screen("Ending Screen", 0);
            var ending = ui.AddComponent<EndingScreen>();
            ending.styles = Style("Game");
            ending.dialogue = dialogue;
            ending.credits = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Game/Data/Credits.txt");
            ui.SetActive(true);
            AddPauseMenu();
            Save(path);
        }

        // ---------------------------------------------------------------- Day scenes

        /// <summary>The tournament hall of the prologue.</summary>
        private static void BuildPrologue(string path)
        {
            var day = new DayParts("prologue", "Prologue", new Color32(58, 72, 96, 255));
            Room("Tournament Hall", day.Floor, day.Wall, Vector2.zero);

            day.Talker(new Vector2(3f, 1.5f));
            day.Look("Trophy", new Vector2(-4.5f, 2.5f));
            var seat = Prop("Your Seat", day.Table, new Vector2(0, -1f), true).AddComponent<NightGate>();
            seat.knot = "prologue_sleep";
            seat.prompt = "Play the final";

            day.Finish(Vector2.zero + new Vector2(-2f, 0.5f));
            Save(path);
        }

        /// <summary>Home: a bedroom with the bed and the card desk, and a hallway with someone to talk to.</summary>
        private static void BuildHome(string path, string act, string title, Color32 floorColor)
        {
            var day = new DayParts(act, title, floorColor);
            Room("Bedroom", day.Floor, day.Wall, Vector2.zero);
            Room("Hallway", day.Floor, day.Wall, new Vector2(20, 0));

            var bed = Prop("Bed", day.Bed, new Vector2(-4.5f, 2.5f), true).AddComponent<NightGate>();
            bed.knot = $"{act}_sleep";
            bed.prompt = "Sleep";

            var editor = Screen("Deck Editor", 20);
            editor.AddComponent<DeckEditorScreen>().styles = Style("Game");
            editor.SetActive(true);
            var desk = Prop("Card Desk", day.Table, new Vector2(2.5f, 2.8f), true).AddComponent<DeckDesk>();
            desk.editor = editor.GetComponent<DeckEditorScreen>();
            desk.prompt = "Edit your deck";

            day.Look("Keepsake", new Vector2(-4.5f, -2.5f));
            day.Talker(new Vector2(23f, 1.5f));

            var toHallway = Doorway("Door to Hallway", day.Door, new Vector2(5.5f, 0));
            var toBedroom = Doorway("Door to Bedroom", day.Door, new Vector2(14.5f, 0));
            var inHallway = new GameObject("Arrive in Hallway").transform;
            inHallway.position = new Vector3(15.7f, 0, 0);
            var inBedroom = new GameObject("Arrive in Bedroom").transform;
            inBedroom.position = new Vector3(4.3f, 0, 0);
            toHallway.destination = inHallway;
            toBedroom.destination = inBedroom;

            day.Finish(Vector2.zero);
            Save(path);
        }

        /// <summary>What every day scene has: art, light, camera, dialogue, player and menus.</summary>
        private class DayParts
        {
            public readonly Sprite Floor, Wall, Bed, Table, Door;
            private readonly Sprite _player, _npc, _chest;
            private readonly string _act, _title;
            private readonly Camera _camera;
            private readonly DialogueBox _dialogue;

            public DayParts(string act, string title, Color32 floorColor)
            {
                _act = act;
                _title = title;
                var line = (Color32)Color.Lerp(floorColor, Color.black, 0.25f);
                Floor = PlaceholderArt.Tile($"floor_{act}", floorColor, line);
                Wall = PlaceholderArt.Tile("wall", new Color32(46, 40, 66, 255), new Color32(96, 86, 128, 255));
                Bed = PlaceholderArt.Block("bed", 48, 64, new Color32(170, 70, 80, 255), new Color32(60, 30, 40, 255));
                Table = PlaceholderArt.Block("desk", 64, 32, new Color32(120, 96, 70, 255), new Color32(56, 40, 28, 255));
                Door = PlaceholderArt.Block("door", 32, 48, new Color32(120, 80, 50, 255), new Color32(50, 30, 20, 255));
                _chest = PlaceholderArt.Block("chest", 40, 32, new Color32(130, 90, 60, 255), new Color32(50, 30, 20, 255));
                _player = PlaceholderArt.Character("player", new Color32(70, 120, 170, 255));
                _npc = PlaceholderArt.Character("test_character", new Color32(150, 110, 60, 255));

                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                _camera = AddCamera(4.5f);
                new GameObject("Global Light").AddComponent<Light2D>().lightType = Light2D.LightType.Global;
                _dialogue = AddDialogue("Assets/_Game/Dialogue/Story", 10, false);
            }

            public void Talker(Vector2 position)
            {
                var talker = Prop("Someone", _npc, position, true).AddComponent<Examine>();
                talker.knot = $"{_act}_talk";
                talker.prompt = "Talk";
            }

            public void Look(string name, Vector2 position) =>
                Prop(name, _chest, position, true).AddComponent<Examine>().knot = $"{_act}_object";

            public void Finish(Vector2 start)
            {
                var hero = Hero(_player, _dialogue);
                hero.transform.position = start;
                _camera.transform.position = new Vector3(start.x, start.y, -10);
                _camera.gameObject.AddComponent<CameraFollow>().target = hero.transform;

                var hud = Screen("HUD", 0);
                hud.SetActive(true);
                var director = new GameObject("Day Director").AddComponent<DayDirector>();
                director.dialogue = _dialogue;
                director.hud = hud.GetComponent<UIDocument>();
                director.styles = Style("Game");
                director.title = _title;
                director.openingKnot = $"{_act}_morning";
                AddPauseMenu();
            }
        }

        private static GameObject Hero(Sprite sprite, DialogueBox dialogue)
        {
            var hero = new GameObject("Player") { tag = "Player" };
            var renderer = hero.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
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
            return hero;
        }

        // ---------------------------------------------------------------- Test rooms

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
            dialogue.portraits.Add(new DialogueBox.Picture { id = "test", sprite = portrait });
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

            var hero = Hero(player, dialogue);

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
