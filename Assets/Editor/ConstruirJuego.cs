using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Herramienta del editor: crea los prefabs (Moneda y 3 enemigos) con sus animaciones
/// y decora la escena usando los sprites que ya están en tu proyecto.
/// Menú: Tools > Juego
/// </summary>
public static class ConstruirJuego
{
    private const string PrefabsDir = "Assets/Prefabs";
    private const string AnimDir = "Assets/Animation";
    private const string TilesSheet = "tilemap";
    private const string CharsSheet = "tilemap-characters";

    // Los sprites de personajes vienen a 100 píxeles por unidad y el suelo a 18.
    // Con esta escala un enemigo mide aprox. 1 unidad de alto (como tu jugador).
    private const float EnemyScale = 4f;

    private class EnemyDef
    {
        public string Name;
        public int FrameA;
        public int FrameB;
        public EnemyDef(string name, int a, int b) { Name = name; FrameA = a; FrameB = b; }
    }

    private static readonly EnemyDef[] Enemies =
    {
        new EnemyDef("Enemigo_Verde", 0, 1),
        new EnemyDef("Enemigo_Azul", 3, 4),
        new EnemyDef("Enemigo_Rosa", 5, 6),
    };

    // ---------------------------------------------------------------- Menú

    [MenuItem("Tools/Juego/Hacer todo (prefabs + escenario)")]
    public static void HacerTodo()
    {
        if (!PuedeTrabajar()) return;
        if (!CrearPrefabsInterno()) return;
        DecorarInterno();
    }

    [MenuItem("Tools/Juego/1) Crear prefabs (moneda y 3 enemigos)")]
    public static void CrearPrefabs()
    {
        if (!PuedeTrabajar()) return;
        if (CrearPrefabsInterno())
            EditorUtility.DisplayDialog("Listo", "Prefabs creados en Assets/Prefabs:\nMoneda, Enemigo_Verde, Enemigo_Azul y Enemigo_Rosa.", "OK");
    }

    [MenuItem("Tools/Juego/2) Decorar escenario y colocar prefabs")]
    public static void DecorarEscenario()
    {
        if (!PuedeTrabajar()) return;
        DecorarInterno();
    }

    private static bool PuedeTrabajar()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Sal del modo Play", "Detén el juego (botón Play) y vuelve a ejecutar la herramienta.", "OK");
            return false;
        }
        return true;
    }

    // ------------------------------------------------------- Carga de sprites

    private static Dictionary<string, Sprite> CargarSprites(string sheetName)
    {
        string path = null;
        foreach (string guid in AssetDatabase.FindAssets(sheetName + " t:Texture2D"))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(p) == sheetName) { path = p; break; }
        }

        if (path == null)
        {
            Debug.LogError("[ConstruirJuego] No encontré la imagen '" + sheetName + ".png' en el proyecto.");
            return null;
        }

        var result = new Dictionary<string, Sprite>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (o is Sprite s) result[s.name] = s;
        }

        if (result.Count == 0)
            Debug.LogError("[ConstruirJuego] '" + path + "' no tiene sprites cortados (Sprite Mode = Multiple).");

        return result.Count == 0 ? null : result;
    }

    private static Sprite SpT(Dictionary<string, Sprite> d, int index)
    {
        return Buscar(d, TilesSheet + "_" + index);
    }

    private static Sprite SpC(Dictionary<string, Sprite> d, int index)
    {
        return Buscar(d, CharsSheet + "_" + index);
    }

    private static Sprite Buscar(Dictionary<string, Sprite> d, string name)
    {
        if (d.TryGetValue(name, out Sprite s)) return s;
        Debug.LogError("[ConstruirJuego] No encontré el sprite '" + name + "'.");
        return null;
    }

    // ---------------------------------------------------------- Carpetas

    private static void AsegurarCarpeta(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            AssetDatabase.CreateFolder(parent, name);
    }

    // ----------------------------------------------------- Animaciones (helpers)

    private static AnimationClip NuevoClip(string path)
    {
        AssetDatabase.DeleteAsset(path);
        var clip = new AnimationClip { frameRate = 30f };
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    // Se llama cuando el clip ya tiene todas sus curvas (así el largo queda bien calculado).
    private static void TerminarClip(AnimationClip clip, bool loop)
    {
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
    }

    private static void CurvaSprite(AnimationClip clip, string childPath, params (float t, Sprite s)[] frames)
    {
        var keys = new ObjectReferenceKeyframe[frames.Length];
        for (int i = 0; i < frames.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = frames[i].t, value = frames[i].s };

        var binding = EditorCurveBinding.PPtrCurve(childPath, typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
    }

    // Curva con tangentes lineales entre puntos (movimiento uniforme, sin rebotes raros).
    private static void CurvaFloat(AnimationClip clip, string childPath, System.Type type, string property, params (float t, float v)[] points)
    {
        var keys = new Keyframe[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            float inSlope = 0f, outSlope = 0f;
            if (i > 0) inSlope = (points[i].v - points[i - 1].v) / (points[i].t - points[i - 1].t);
            if (i < points.Length - 1) outSlope = (points[i + 1].v - points[i].v) / (points[i + 1].t - points[i].t);
            if (i == 0) inSlope = outSlope;
            if (i == points.Length - 1) outSlope = inSlope;
            keys[i] = new Keyframe(points[i].t, points[i].v, inSlope, outSlope);
        }
        clip.SetCurve(childPath, type, property, new AnimationCurve(keys));
    }

    private static void EscalaConstante(AnimationClip clip, string childPath, float x, float y, float length)
    {
        CurvaFloat(clip, childPath, typeof(Transform), "localScale.x", (0f, x), (length, x));
        CurvaFloat(clip, childPath, typeof(Transform), "localScale.y", (0f, y), (length, y));
    }

    // ------------------------------------------------------------- Prefabs

    private static bool CrearPrefabsInterno()
    {
        var tiles = CargarSprites(TilesSheet);
        var chars = CargarSprites(CharsSheet);
        if (tiles == null || chars == null) return false;

        AsegurarCarpeta("Assets", "Prefabs");
        AsegurarCarpeta("Assets", "Animation");
        AsegurarCarpeta(AnimDir, "Monedas");
        AsegurarCarpeta(AnimDir, "Enemigos");

        bool ok = CrearMoneda(tiles);
        foreach (EnemyDef def in Enemies)
            ok &= CrearEnemigo(chars, def);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return ok;
    }

    private static bool CrearMoneda(Dictionary<string, Sprite> tiles)
    {
        Sprite cara = SpT(tiles, 155);   // moneda de frente
        Sprite canto = SpT(tiles, 156);  // moneda de canto
        if (cara == null || canto == null) return false;

        string dir = AnimDir + "/Monedas";

        // Giro: la moneda se afina, se ve de canto y vuelve a la cara; flota un poquito.
        var spin = NuevoClip(dir + "/Moneda_Giro.anim");
        CurvaSprite(spin, "Sprite", (0f, cara), (0.25f, canto), (0.5f, cara), (0.75f, canto), (1f, cara));
        CurvaFloat(spin, "Sprite", typeof(Transform), "localScale.x",
            (0f, 1f), (0.125f, 0.55f), (0.25f, 1f), (0.375f, 0.55f), (0.5f, 1f), (0.625f, 0.55f), (0.75f, 1f), (0.875f, 0.55f), (1f, 1f));
        CurvaFloat(spin, "Sprite", typeof(Transform), "localScale.y", (0f, 1f), (1f, 1f));
        CurvaFloat(spin, "Sprite", typeof(Transform), "localPosition.y", (0f, 0f), (0.5f, 0.06f), (1f, 0f));
        CurvaFloat(spin, "Sprite", typeof(SpriteRenderer), "m_Color.a", (0f, 1f), (1f, 1f));

        TerminarClip(spin, true);

        // Recoger: sube, crece un poco y se desvanece.
        var collect = NuevoClip(dir + "/Moneda_Recoger.anim");
        CurvaSprite(collect, "Sprite", (0f, cara), (0.4f, cara));
        CurvaFloat(collect, "Sprite", typeof(Transform), "localPosition.y", (0f, 0f), (0.4f, 0.9f));
        CurvaFloat(collect, "Sprite", typeof(Transform), "localScale.x", (0f, 1f), (0.15f, 1.5f), (0.4f, 0.3f));
        CurvaFloat(collect, "Sprite", typeof(Transform), "localScale.y", (0f, 1f), (0.15f, 1.5f), (0.4f, 0.3f));
        CurvaFloat(collect, "Sprite", typeof(SpriteRenderer), "m_Color.a", (0f, 1f), (0.25f, 1f), (0.4f, 0f));

        TerminarClip(collect, false);

        // Animator
        string ctrlPath = dir + "/Moneda.controller";
        AssetDatabase.DeleteAsset(ctrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("Collected", AnimatorControllerParameterType.Trigger);
        var sm = ctrl.layers[0].stateMachine;

        var stSpin = sm.AddState("Spin");
        stSpin.motion = spin;
        sm.defaultState = stSpin;

        var stCollect = sm.AddState("Collect");
        stCollect.motion = collect;

        var t = sm.AddAnyStateTransition(stCollect);
        t.hasExitTime = false;
        t.duration = 0f;
        t.canTransitionToSelf = false;
        t.AddCondition(AnimatorConditionMode.If, 0f, "Collected");
        EditorUtility.SetDirty(ctrl);

        // Prefab
        var root = new GameObject("Moneda");
        var circle = root.AddComponent<CircleCollider2D>();
        circle.isTrigger = true;
        circle.radius = 0.4f;
        var animator = root.AddComponent<Animator>();
        animator.runtimeAnimatorController = ctrl;
        root.AddComponent<Coin>();

        var child = new GameObject("Sprite");
        child.transform.SetParent(root.transform, false);
        var sr = child.AddComponent<SpriteRenderer>();
        sr.sprite = cara;
        sr.sortingOrder = 1;

        PrefabUtility.SaveAsPrefabAsset(root, PrefabsDir + "/Moneda.prefab");
        Object.DestroyImmediate(root);
        return true;
    }

    private static bool CrearEnemigo(Dictionary<string, Sprite> chars, EnemyDef def)
    {
        Sprite a = SpC(chars, def.FrameA);
        Sprite b = SpC(chars, def.FrameB);
        if (a == null || b == null) return false;

        string dir = AnimDir + "/Enemigos";
        float s = EnemyScale;

        // Caminar (lento): alterna los dos cuadros.
        var walk = NuevoClip(dir + "/" + def.Name + "_Caminar.anim");
        CurvaSprite(walk, "Sprite", (0f, a), (0.4f, b), (0.8f, a));
        EscalaConstante(walk, "Sprite", s, s, 0.8f);

        TerminarClip(walk, true);

        // Saltar: se estira hacia arriba mientras está en el aire.
        var jump = NuevoClip(dir + "/" + def.Name + "_Saltar.anim");
        CurvaSprite(jump, "Sprite", (0f, a), (0.5f, a));
        CurvaFloat(jump, "Sprite", typeof(Transform), "localScale.x", (0f, s * 0.95f), (0.25f, s * 0.88f), (0.5f, s * 0.95f));
        CurvaFloat(jump, "Sprite", typeof(Transform), "localScale.y", (0f, s * 1.05f), (0.25f, s * 1.15f), (0.5f, s * 1.05f));

        TerminarClip(jump, true);

        // Animator: Walk <-> Jump con el bool "isJumping"
        string ctrlPath = dir + "/" + def.Name + ".controller";
        AssetDatabase.DeleteAsset(ctrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("isJumping", AnimatorControllerParameterType.Bool);
        var sm = ctrl.layers[0].stateMachine;

        var stWalk = sm.AddState("Walk");
        stWalk.motion = walk;
        sm.defaultState = stWalk;
        var stJump = sm.AddState("Jump");
        stJump.motion = jump;

        var toJump = stWalk.AddTransition(stJump);
        toJump.hasExitTime = false;
        toJump.duration = 0f;
        toJump.AddCondition(AnimatorConditionMode.If, 0f, "isJumping");

        var toWalk = stJump.AddTransition(stWalk);
        toWalk.hasExitTime = false;
        toWalk.duration = 0f;
        toWalk.AddCondition(AnimatorConditionMode.IfNot, 0f, "isJumping");
        EditorUtility.SetDirty(ctrl);

        // Prefab
        var root = new GameObject(def.Name);

        var rb = root.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 2f;
        rb.mass = 3f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        Vector2 size = (Vector2)a.bounds.size * s;
        var box = root.AddComponent<BoxCollider2D>();
        box.size = new Vector2(size.x * 0.8f, size.y * 0.88f);
        box.offset = new Vector2(0f, -(size.y - box.size.y) / 2f);

        var animator = root.AddComponent<Animator>();
        animator.runtimeAnimatorController = ctrl;
        root.AddComponent<Enemy>();

        var child = new GameObject("Sprite");
        child.transform.SetParent(root.transform, false);
        child.transform.localScale = new Vector3(s, s, 1f);
        var sr = child.AddComponent<SpriteRenderer>();
        sr.sprite = a;
        sr.sortingOrder = 1;

        PrefabUtility.SaveAsPrefabAsset(root, PrefabsDir + "/" + def.Name + ".prefab");
        Object.DestroyImmediate(root);
        return true;
    }

    // ------------------------------------------------------------ Escenario

    private static void DecorarInterno()
    {
        var tiles = CargarSprites(TilesSheet);
        if (tiles == null) return;

        GameObject coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Moneda.prefab");
        if (coinPrefab == null)
        {
            if (!CrearPrefabsInterno()) return;
            coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Moneda.prefab");
        }

        ObtenerSuelo(out float groundTop);

        Scene scene = SceneManager.GetActiveScene();
        foreach (string n in new[] { "Decoracion", "Plataformas", "Monedas", "Enemigos" })
            BorrarSiExiste(n);

        Transform deco = NuevoGrupo("Decoracion");
        Transform plataformas = NuevoGrupo("Plataformas");
        Transform monedas = NuevoGrupo("Monedas");
        Transform enemigos = NuevoGrupo("Enemigos");

        // ---- Decoración (detrás del jugador y del suelo: z = 1)
        Arbol(deco, tiles, -9.0f, groundTop);
        Arbol(deco, tiles, 8.9f, groundTop);

        Prop(deco, SpT(tiles, 124), -7.6f, groundTop);   // pinos
        Prop(deco, SpT(tiles, 124), 1.3f, groundTop);
        Prop(deco, SpT(tiles, 124), 10.9f, groundTop);

        Prop(deco, SpT(tiles, 125), 0.9f, groundTop);    // cactus
        Prop(deco, SpT(tiles, 125), 3.0f, groundTop);

        Prop(deco, SpT(tiles, 145), -9.9f, groundTop);   // hongos
        Prop(deco, SpT(tiles, 145), -0.8f, groundTop);
        Prop(deco, SpT(tiles, 145), 7.7f, groundTop);
        Prop(deco, SpT(tiles, 145), 11.2f, groundTop);

        Prop(deco, SpT(tiles, 123), -6.6f, groundTop);   // pastitos
        Prop(deco, SpT(tiles, 142), -1.9f, groundTop);
        Prop(deco, SpT(tiles, 123), 2.2f, groundTop);
        Prop(deco, SpT(tiles, 142), 7.2f, groundTop);
        Prop(deco, SpT(tiles, 123), 9.9f, groundTop);
        Prop(deco, SpT(tiles, 142), -10.8f, groundTop);

        Prop(deco, SpT(tiles, 105), -0.2f, groundTop);   // cerca
        Prop(deco, SpT(tiles, 106), 0.85f, groundTop);

        Prop(deco, SpT(tiles, 85), -5.6f, groundTop);    // letrero hacia la derecha
        Prop(deco, SpT(tiles, 88), 8.4f, groundTop);     // flecha cerca de la meta
        Prop(deco, SpT(tiles, 110), 10.0f, groundTop);   // bandera

        // ---- Plataformas con colisión (capa Ground, para que el jugador pueda pisarlas)
        // Salto del jugador ~1.25 unidades, así que cada escalón mide 1 de alto.
        Plataforma(plataformas, tiles, "Colina_A_piso1", new[] { 1, 2, 3 }, -4.5f, groundTop + 0.5f);
        Plataforma(plataformas, tiles, "Colina_A_piso2", new[] { 1, 3 }, -3.5f, groundTop + 1.5f);
        Plataforma(plataformas, tiles, "Colina_B_piso1", new[] { 1, 2, 3 }, 4.5f, groundTop + 0.5f);
        Plataforma(plataformas, tiles, "Colina_B_piso2", new[] { 0 }, 5.5f, groundTop + 1.5f);

        // ---- Monedas
        float g = groundTop;
        var coinPositions = new[]
        {
            new Vector2(-6.4f, g + 0.55f), new Vector2(-5.8f, g + 0.55f),
            new Vector2(-4.5f, g + 1.55f),
            new Vector2(-3.5f, g + 2.55f), new Vector2(-2.5f, g + 2.55f),
            new Vector2(-1.0f, g + 0.55f), new Vector2(-0.3f, g + 1.1f), new Vector2(0.4f, g + 1.1f), new Vector2(1.1f, g + 0.55f),
            new Vector2(4.5f, g + 1.55f), new Vector2(5.5f, g + 2.55f), new Vector2(6.5f, g + 1.55f),
            new Vector2(8.2f, g + 0.55f), new Vector2(9.0f, g + 0.55f),
        };
        foreach (Vector2 p in coinPositions)
            ColocarPrefab(coinPrefab, monedas, new Vector3(p.x, p.y, 0f));

        // ---- Enemigos (lentos, patrullan y saltan)
        ColocarEnemigo(enemigos, "Enemigo_Verde", 0.0f, groundTop, 1.4f);
        ColocarEnemigo(enemigos, "Enemigo_Rosa", 2.4f, groundTop, 1.0f);
        ColocarEnemigo(enemigos, "Enemigo_Azul", 8.3f, groundTop, 1.2f);

        // ---- Contador de monedas
        if (Object.FindFirstObjectByType<CoinHUD>() == null)
        {
            var hud = new GameObject("HUD_Monedas");
            hud.AddComponent<CoinHUD>();
            Undo.RegisterCreatedObjectUndo(hud, "Crear HUD");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorUtility.DisplayDialog("Listo",
            "Se crearon los prefabs y se decoró la escena.\n\nGuarda la escena con Ctrl+S y pulsa Play.", "OK");
    }

    private static void ObtenerSuelo(out float groundTop)
    {
        groundTop = -3f; // valor de tu escena actual
        GameObject suelo = GameObject.Find("Suelo");
        if (suelo == null) return;

        var tm = suelo.GetComponent<Tilemap>();
        if (tm == null) return;

        BoundsInt bounds = tm.cellBounds;
        groundTop = tm.CellToWorld(new Vector3Int(bounds.xMin, bounds.yMax, 0)).y;
    }

    private static void BorrarSiExiste(string name)
    {
        GameObject old;
        while ((old = GameObject.Find(name)) != null)
            Undo.DestroyObjectImmediate(old);
    }

    private static Transform NuevoGrupo(string name)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Crear " + name);
        return go.transform;
    }

    private static SpriteRenderer AgregarSprite(Transform parent, Sprite sprite, Vector3 localPos, int order, string name = null)
    {
        if (sprite == null) return null;
        var go = new GameObject(name ?? sprite.name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }

    // Objeto apoyado sobre el suelo, detrás del jugador.
    private static void Prop(Transform parent, Sprite sprite, float x, float groundTop)
    {
        if (sprite == null) return;
        float y = groundTop + sprite.bounds.extents.y + 0.03f;
        AgregarSprite(parent, sprite, new Vector3(x, y, 1f), 0);
    }

    // Árbol grande armado con piezas: copa 3x2 + tronco 2.
    private static void Arbol(Transform parent, Dictionary<string, Sprite> t, float x, float groundTop)
    {
        var tree = new GameObject("Arbol");
        tree.transform.SetParent(parent, false);
        tree.transform.position = new Vector3(x, groundTop, 1f);

        AgregarSprite(tree.transform, SpT(t, 135), new Vector3(0f, 0.5f, 0f), 0);   // base del tronco
        AgregarSprite(tree.transform, SpT(t, 116), new Vector3(0f, 1.5f, 0f), 0);   // tronco con ramas

        AgregarSprite(tree.transform, SpT(t, 77), new Vector3(-1f, 2.5f, 0f), 1);   // copa, fila de abajo
        AgregarSprite(tree.transform, SpT(t, 78), new Vector3(0f, 2.5f, 0f), 1);
        AgregarSprite(tree.transform, SpT(t, 79), new Vector3(1f, 2.5f, 0f), 1);

        AgregarSprite(tree.transform, SpT(t, 17), new Vector3(-1f, 3.5f, 0f), 1);   // copa, fila de arriba
        AgregarSprite(tree.transform, SpT(t, 18), new Vector3(0f, 3.5f, 0f), 1);
        AgregarSprite(tree.transform, SpT(t, 19), new Vector3(1f, 3.5f, 0f), 1);
    }

    // Plataforma sólida: una fila de bloques y un collider del mismo tamaño en la capa Ground.
    private static void Plataforma(Transform parent, Dictionary<string, Sprite> t, string name, int[] tileIndices, float firstX, float centerY)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(firstX + (tileIndices.Length - 1) / 2f, centerY, 0f);

        int groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer >= 0) go.layer = groundLayer;

        for (int i = 0; i < tileIndices.Length; i++)
        {
            float localX = i - (tileIndices.Length - 1) / 2f;
            AgregarSprite(go.transform, SpT(t, tileIndices[i]), new Vector3(localX, 0f, 0f), 0);
        }

        var box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(tileIndices.Length, 1f);
    }

    private static GameObject ColocarPrefab(GameObject prefab, Transform parent, Vector3 position)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.position = position;
        Undo.RegisterCreatedObjectUndo(go, "Colocar " + prefab.name);
        return go;
    }

    private static void ColocarEnemigo(Transform parent, string prefabName, float x, float groundTop, float patrol)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/" + prefabName + ".prefab");
        if (prefab == null)
        {
            Debug.LogError("[ConstruirJuego] Falta el prefab " + prefabName);
            return;
        }

        var go = ColocarPrefab(prefab, parent, new Vector3(x, groundTop + 1f, 0f));
        var sr = go.GetComponentInChildren<SpriteRenderer>();
        float height = sr != null ? sr.bounds.size.y : 1f;
        go.transform.position = new Vector3(x, groundTop + height / 2f + 0.03f, 0f);

        var enemy = go.GetComponent<Enemy>();
        if (enemy != null)
        {
            var so = new SerializedObject(enemy);
            so.FindProperty("patrolDistance").floatValue = patrol;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
