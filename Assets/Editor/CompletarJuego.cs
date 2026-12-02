using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/// <summary>
/// Herramienta del editor: agrega al juego las vidas, los corazones, los pinchos,
/// los sonidos y la pantalla de Game Over.
/// Menú: Tools > Juego > 3) Completar juego
/// Se puede ejecutar varias veces: borra lo que creó antes y lo vuelve a crear.
/// </summary>
public static class CompletarJuego
{
    private const string ItemsDir = "Assets/Splites/Items";
    private const string SoundsDir = "Assets/Sonidos";
    private const string PrefabsDir = "Assets/Prefabs";

    [MenuItem("Tools/Juego/3) Completar juego (vidas, sonidos, Game Over)")]
    public static void Completar()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Sal del modo Play", "Detén el juego (botón Play) y vuelve a ejecutar la herramienta.", "OK");
            return;
        }

        Playercontroller pc = Object.FindFirstObjectByType<Playercontroller>();
        if (pc == null)
        {
            EditorUtility.DisplayDialog("Falta el jugador", "No encontré el jugador en la escena abierta. Abre SampleScene y vuelve a intentar.", "OK");
            return;
        }

        ConfigurarImagenes();

        Sprite full = CargarSprite("corazon_lleno");
        Sprite empty = CargarSprite("corazon_vacio");
        Sprite spikes = CargarSprite("pinchos");
        if (full == null || empty == null || spikes == null) return;

        GameObject heartPrefab = CrearPrefabCorazon(full);
        GameObject spikePrefab = CrearPrefabPinchos(spikes);

        PlayerLife life = PrepararJugador(pc.gameObject);
        PrepararSonidos();
        PrepararInterfaz(life, full, empty);
        ColocarObjetos(heartPrefab, spikePrefab);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Listo",
            "Se agregaron vidas, corazones, pinchos, sonidos y pantalla de Game Over.\n\nGuarda la escena con Ctrl+S y pulsa Play.", "OK");
    }

    // ---------------------------------------------------------- Imágenes

    private static void ConfigurarImagenes()
    {
        AssetDatabase.Refresh();
        foreach (string name in new[] { "corazon_lleno", "corazon_vacio", "pinchos" })
        {
            string path = ItemsDir + "/" + name + ".png";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
    }

    private static Sprite CargarSprite(string name)
    {
        string path = ItemsDir + "/" + name + ".png";
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
            Debug.LogError("[CompletarJuego] No encontré el sprite " + path + ". ¿Copiaste la carpeta Assets/Splites/Items?");
        return sprite;
    }

    // ----------------------------------------------------------- Prefabs

    private static void AsegurarCarpeta(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            AssetDatabase.CreateFolder(parent, name);
    }

    private static GameObject CrearPrefabCorazon(Sprite sprite)
    {
        AsegurarCarpeta("Assets", "Prefabs");

        var root = new GameObject("Corazon");
        var circle = root.AddComponent<CircleCollider2D>();
        circle.isTrigger = true;
        circle.radius = 0.4f;
        root.AddComponent<HealthItem>(); // por defecto cura 1 vida

        var child = new GameObject("Sprite");
        child.transform.SetParent(root.transform, false);
        child.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
        var sr = child.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 1;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabsDir + "/Corazon.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CrearPrefabPinchos(Sprite sprite)
    {
        AsegurarCarpeta("Assets", "Prefabs");

        var root = new GameObject("Pinchos");
        var box = root.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(0.8f, 0.4f);
        box.offset = new Vector2(0f, -0.2f);

        var item = root.AddComponent<HealthItem>();
        var so = new SerializedObject(item);
        so.FindProperty("mode").enumValueIndex = (int)HealthItem.Mode.Hurt;
        so.ApplyModifiedPropertiesWithoutUndo();

        var child = new GameObject("Sprite");
        child.transform.SetParent(root.transform, false);
        var sr = child.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 1;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabsDir + "/Pinchos.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    // ----------------------------------------------------------- Jugador

    private static PlayerLife PrepararJugador(GameObject player)
    {
        var life = player.GetComponent<PlayerLife>();
        if (life == null) life = Undo.AddComponent<PlayerLife>(player);
        if (player.GetComponent<PlayerSounds>() == null) Undo.AddComponent<PlayerSounds>(player);
        return life;
    }

    // ----------------------------------------------------------- Sonidos

    private static void PrepararSonidos()
    {
        var manager = Object.FindFirstObjectByType<SoundManager>();
        if (manager == null)
        {
            var go = new GameObject("Sonidos");
            Undo.RegisterCreatedObjectUndo(go, "Crear Sonidos");
            manager = go.AddComponent<SoundManager>();
        }

        var so = new SerializedObject(manager);
        AsignarClip(so, "jump", "sfx_salto");
        AsignarClip(so, "coin", "sfx_moneda");
        AsignarClip(so, "hurt", "sfx_dano");
        AsignarClip(so, "heal", "sfx_curar");
        AsignarClip(so, "gameOver", "sfx_gameover");
        AsignarClip(so, "win", "sfx_victoria");
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AsignarClip(SerializedObject so, string field, string file)
    {
        string path = SoundsDir + "/" + file + ".wav";
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null)
        {
            Debug.LogError("[CompletarJuego] No encontré el sonido " + path + ". ¿Copiaste la carpeta Assets/Sonidos?");
            return;
        }
        so.FindProperty(field).objectReferenceValue = clip;
    }

    // --------------------------------------------------------- Interfaz

    private static void PrepararInterfaz(PlayerLife life, Sprite full, Sprite empty)
    {
        BorrarSiExiste("Interfaz");

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Canvas
        var canvasGo = new GameObject("Interfaz", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGo, "Crear Interfaz");
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Corazones (arriba a la derecha)
        int count = life.MaxLives;
        var hearts = new Image[count];
        for (int i = 0; i < count; i++)
        {
            var h = new GameObject("Corazon_" + (i + 1), typeof(RectTransform), typeof(Image));
            h.transform.SetParent(canvasGo.transform, false);
            var rect = (RectTransform)h.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
            rect.sizeDelta = new Vector2(72f, 72f);
            rect.anchoredPosition = new Vector2(-30f - i * 80f, -30f);

            var img = h.GetComponent<Image>();
            img.sprite = full;
            img.preserveAspect = true;
            img.raycastTarget = false;
            hearts[i] = img;
        }

        // Pantalla de Game Over y pantalla de Nivel completado
        GameObject panel = CrearPantalla(canvasGo.transform, font, "FinDelJuego", "FIN DEL JUEGO",
            new Color(1f, 0.35f, 0.35f), "Reiniciar (R)", out Text coins, out Button button);
        GameObject winPanel = CrearPantalla(canvasGo.transform, font, "NivelCompleto", "¡NIVEL COMPLETADO!",
            new Color(1f, 0.85f, 0.25f), "Jugar otra vez (R)", out Text winCoins, out Button winButton);

        // EventSystem con el nuevo Input System (el proyecto no usa el input viejo)
        var eventSystem = Object.FindFirstObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            var esGo = new GameObject("EventSystem", typeof(EventSystem));
            Undo.RegisterCreatedObjectUndo(esGo, "Crear EventSystem");
            eventSystem = esGo.GetComponent<EventSystem>();
        }
        var oldModule = eventSystem.GetComponent<StandaloneInputModule>();
        if (oldModule != null) Object.DestroyImmediate(oldModule);
        var module = eventSystem.GetComponent<InputSystemUIInputModule>();
        if (module == null) module = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();

        // GameUI con todas las referencias
        var ui = canvasGo.AddComponent<GameUI>();
        var so = new SerializedObject(ui);
        so.FindProperty("player").objectReferenceValue = life;
        so.FindProperty("heartFull").objectReferenceValue = full;
        so.FindProperty("heartEmpty").objectReferenceValue = empty;
        so.FindProperty("gameOverPanel").objectReferenceValue = panel;
        so.FindProperty("restartButton").objectReferenceValue = button;
        so.FindProperty("finalCoinsText").objectReferenceValue = coins;
        so.FindProperty("victoryPanel").objectReferenceValue = winPanel;
        so.FindProperty("victoryButton").objectReferenceValue = winButton;
        so.FindProperty("victoryCoinsText").objectReferenceValue = winCoins;
        SerializedProperty array = so.FindProperty("hearts");
        array.arraySize = count;
        for (int i = 0; i < count; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = hearts[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        panel.SetActive(false);
        winPanel.SetActive(false);
    }

    private static GameObject CrearPantalla(Transform canvas, Font font, string name, string title, Color titleColor,
        string buttonText, out Text coinsText, out Button button)
    {
        var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas, false);
        var panelRect = (RectTransform)panel.transform;
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = panelRect.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0.05f, 0.05f, 0.1f, 0.8f);

        CrearTexto(panel.transform, font, "Titulo", title, 110, new Vector2(0f, 190f), titleColor);
        coinsText = CrearTexto(panel.transform, font, "Monedas", "Monedas: 0", 56, new Vector2(0f, 40f), Color.white);

        var buttonGo = new GameObject("BotonReiniciar", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonGo.transform.SetParent(panel.transform, false);
        var buttonRect = (RectTransform)buttonGo.transform;
        buttonRect.anchorMin = buttonRect.anchorMax = buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.sizeDelta = new Vector2(560f, 110f);
        buttonRect.anchoredPosition = new Vector2(0f, -140f);
        var buttonImage = buttonGo.GetComponent<Image>();
        buttonImage.color = new Color(0.2f, 0.6f, 0.35f);
        button = buttonGo.GetComponent<Button>();
        button.targetGraphic = buttonImage;
        CrearTexto(buttonGo.transform, font, "Texto", buttonText, 54, Vector2.zero, Color.white);
        return panel;
    }

    private static Text CrearTexto(Transform parent, Font font, string name, string content, int size, Vector2 position, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(1400f, 160f);
        rect.anchoredPosition = position;

        var text = go.GetComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.color = color;
        text.text = content;
        text.raycastTarget = false;
        return text;
    }

    // ----------------------------------------------------------- Objetos

    private static void ColocarObjetos(GameObject heartPrefab, GameObject spikePrefab)
    {
        BorrarSiExiste("Objetos");
        var group = new GameObject("Objetos");
        Undo.RegisterCreatedObjectUndo(group, "Crear Objetos");

        float g = ObtenerSuelo();

        // Corazones en el suelo, lejos de los enemigos.
        Colocar(heartPrefab, group.transform, new Vector3(-7.6f, g + 0.55f, 0f));
        Colocar(heartPrefab, group.transform, new Vector3(7.7f, g + 0.55f, 0f));

        // Pinchos: hay que saltarlos. Las monedas de arriba son el premio por arriesgarse.
        Colocar(spikePrefab, group.transform, new Vector3(-6.1f, g + 0.5f, 0f));
        Colocar(spikePrefab, group.transform, new Vector3(9.7f, g + 0.5f, 0f));
    }

    private static float ObtenerSuelo()
    {
        float groundTop = -3f; // valor de tu escena actual
        GameObject suelo = GameObject.Find("Suelo");
        if (suelo == null) return groundTop;

        var tm = suelo.GetComponent<Tilemap>();
        if (tm == null) return groundTop;

        BoundsInt bounds = tm.cellBounds;
        return tm.CellToWorld(new Vector3Int(bounds.xMin, bounds.yMax, 0)).y;
    }

    private static void Colocar(GameObject prefab, Transform parent, Vector3 position)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.position = position;
        Undo.RegisterCreatedObjectUndo(go, "Colocar " + prefab.name);
    }

    private static void BorrarSiExiste(string name)
    {
        GameObject old;
        while ((old = GameObject.Find(name)) != null)
            Undo.DestroyObjectImmediate(old);
    }
}
