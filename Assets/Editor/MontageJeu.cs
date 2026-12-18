using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Monte la scène du jeu : enclos, bergerie, berger, prefab du mouton, interface.
// Menu : Saute-mouton > Monter la scène. Peut se relancer sans rien casser.
public static class MontageJeu
{
    const string ScenePath = "Assets/Scenes/Jeu.unity";
    const string ModeleMouton = "Assets/Modeles/Mouton.glb";
    const string ModeleBerger = "Assets/Modeles/Berger.glb";
    const string ModeleBarriere = "Assets/Modeles/Barriere.glb";
    const string PrefabMouton = "Assets/Prefabs/Mouton.prefab";

    const float DemiEnclos = 9.6f;

    static readonly string[] Crees = { "Enclos", "Bergerie", "Berger", "Partie", "Interface", "Decor" };

    [MenuItem("Saute-mouton/Monter la scène")]
    public static void Monter()
    {
        ReglerImport(ModeleMouton);
        ReglerImport(ModeleBerger);
        ReglerImport(ModeleBarriere);

        GameObject prefab = CreerPrefabMouton();

        var scene = EditorSceneManager.OpenScene(ScenePath);
        foreach (GameObject racine in scene.GetRootGameObjects())
        {
            if (System.Array.IndexOf(Crees, racine.name) >= 0)
            {
                Object.DestroyImmediate(racine);
            }
        }

        RegleSol();
        CreerEnclos();
        Transform porte = CreerBergerie(prefab);
        GameObject berger = CreerBerger();
        CreerDecor();
        Partie partie = CreerPartie();

        berger.GetComponent<Berger>().partie = partie;
        Bergerie bergerie = GameObject.Find("Bergerie").GetComponent<Bergerie>();
        bergerie.partie = partie;
        bergerie.porte = porte;
        bergerie.moutonPrefab = prefab;

        Camera camera = Camera.main;
        CameraSuivi suivi = camera.GetComponent<CameraSuivi>();
        if (suivi == null)
        {
            suivi = camera.gameObject.AddComponent<CameraSuivi>();
        }
        suivi.cible = berger.transform;
        camera.transform.position = berger.transform.position + suivi.decalage;
        camera.transform.LookAt(berger.transform.position + Vector3.up);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[MontageJeu] Scène montée.");

        string dossier = ArgumentApres("-captures");
        if (!string.IsNullOrEmpty(dossier))
        {
            Captures(dossier, prefab);
        }
    }

    // --- Import des modèles -------------------------------------------------

    static void ReglerImport(string chemin)
    {
        AssetImporter importeur = AssetImporter.GetAtPath(chemin);
        if (importeur == null)
        {
            Debug.LogError("[MontageJeu] Modèle introuvable : " + chemin);
            return;
        }

        // glTFast : on veut des animations « Legacy », jouées par le composant Animation.
        SerializedObject so = new SerializedObject(importeur);
        SerializedProperty p = so.GetIterator();
        bool change = false;
        while (p.Next(true))
        {
            if (p.propertyType == SerializedPropertyType.Enum && p.name.ToLower().Contains("animationmethod"))
            {
                Debug.Log("[MontageJeu] " + chemin + " " + p.propertyPath + " = " + p.enumNames[p.enumValueIndex]);
                int legacy = System.Array.IndexOf(p.enumNames, "Legacy");
                if (legacy >= 0 && p.enumValueIndex != legacy)
                {
                    p.enumValueIndex = legacy;
                    change = true;
                }
            }
        }
        if (change)
        {
            so.ApplyModifiedPropertiesWithoutUndo();
            importeur.SaveAndReimport();
            Debug.Log("[MontageJeu] " + chemin + " réimporté en Legacy.");
        }
    }

    // Place le modèle sous un parent : posé au sol, centré, à la bonne hauteur.
    static GameObject PoserModele(string chemin, Transform parent, float hauteur)
    {
        GameObject modele = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(modele);
        instance.name = "Modele";
        instance.transform.SetParent(parent, false);

        Bounds b = Limites(instance);
        float echelle = hauteur / b.size.y;
        instance.transform.localScale = Vector3.one * echelle;

        b = Limites(instance);
        Vector3 decalage = parent.position - new Vector3(b.center.x, b.min.y, b.center.z);
        instance.transform.position += decalage;

        foreach (Collider c in instance.GetComponentsInChildren<Collider>())
        {
            Object.DestroyImmediate(c);
        }

        Animation anim = instance.GetComponentInChildren<Animation>();
        string clips = "";
        if (anim != null)
        {
            foreach (AnimationState etat in anim)
            {
                clips += etat.name + ", ";
            }
            anim.playAutomatically = false;
        }
        Debug.Log("[MontageJeu] " + chemin + " taille " + Limites(instance).size +
                  " Animation=" + (anim != null) + " Animator=" + (instance.GetComponentInChildren<Animator>() != null) +
                  " clips: " + clips);
        return instance;
    }

    static Bounds Limites(GameObject objet)
    {
        Renderer[] rendus = objet.GetComponentsInChildren<Renderer>();
        Bounds b = new Bounds(objet.transform.position, Vector3.zero);
        bool premier = true;
        foreach (Renderer r in rendus)
        {
            if (premier)
            {
                b = r.bounds;
                premier = false;
            }
            else
            {
                b.Encapsulate(r.bounds);
            }
        }
        return b;
    }

    // --- Mouton ---------------------------------------------------------------

    static GameObject CreerPrefabMouton()
    {
        Directory.CreateDirectory("Assets/Prefabs");

        GameObject racine = new GameObject("Mouton");
        GameObject modele = PoserModele(ModeleMouton, racine.transform, 1.1f);
        Bounds b = Limites(modele);

        // Le mouton regarde vers +Z : s'il est plus large que long, on le tourne.
        if (b.size.x > b.size.z * 1.2f)
        {
            modele.transform.localRotation = Quaternion.Euler(0f, 90f, 0f) * modele.transform.localRotation;
            b = Limites(modele);
            Vector3 d = racine.transform.position - new Vector3(b.center.x, b.min.y, b.center.z);
            modele.transform.position += d;
            b = Limites(modele);
            Debug.Log("[MontageJeu] Mouton tourné de 90 degrés.");
        }

        racine.AddComponent<Mouton>();

        Rigidbody rb = racine.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        // Le corps : si le berger le touche, il est bousculé.
        BoxCollider corps = racine.AddComponent<BoxCollider>();
        corps.isTrigger = true;
        corps.center = new Vector3(0f, b.size.y * 0.45f, 0f);
        corps.size = new Vector3(b.size.x * 0.75f, b.size.y * 0.8f, b.size.z * 0.75f);

        // Le dos : zone au-dessus du mouton, traversée pendant un saut.
        GameObject dos = new GameObject("Dos");
        dos.transform.SetParent(racine.transform, false);
        BoxCollider zone = dos.AddComponent<BoxCollider>();
        zone.isTrigger = true;
        zone.center = new Vector3(0f, b.size.y + 0.8f, 0f);
        zone.size = new Vector3(b.size.x * 1.1f, 1.6f, b.size.z * 1.1f);
        dos.AddComponent<DosMouton>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(racine, PrefabMouton);
        Object.DestroyImmediate(racine);
        return prefab;
    }

    // --- Décor ----------------------------------------------------------------

    static void RegleSol()
    {
        GameObject sol = GameObject.Find("Sol");
        if (sol == null)
        {
            Debug.LogError("[MontageJeu] Pas de Sol dans la scène.");
            return;
        }
        sol.transform.localScale = new Vector3(90f, 1f, 90f);

        Material m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sol.mat");
        if (m != null)
        {
            Color herbe = new Color(0.45f, 0.68f, 0.3f);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", herbe);
            if (m.HasProperty("_Color")) m.SetColor("_Color", herbe);
            EditorUtility.SetDirty(m);
        }
    }

    static Material Matiere(string nom, Color couleur)
    {
        Directory.CreateDirectory("Assets/Materials");
        string chemin = "Assets/Materials/" + nom + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, chemin);
        }
        m.SetColor("_BaseColor", couleur);
        m.SetFloat("_Smoothness", 0.1f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Bloc(string nom, Transform parent, Vector3 position, Vector3 taille, Material matiere,
                           float rotationZ = 0f, PrimitiveType forme = PrimitiveType.Cube)
    {
        GameObject g = GameObject.CreatePrimitive(forme);
        g.name = nom;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = position;
        g.transform.localScale = taille;
        g.transform.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
        g.GetComponent<Renderer>().sharedMaterial = matiere;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    static void CreerEnclos()
    {
        GameObject enclos = new GameObject("Enclos");

        // Mesurer une barrière.
        GameObject essai = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModeleBarriere));
        Bounds b = Limites(essai);
        bool selonX = b.size.x >= b.size.z;
        float longueurBrute = selonX ? b.size.x : b.size.z;
        float echelle = 1.1f / b.size.y;
        float longueur = longueurBrute * echelle;
        Object.DestroyImmediate(essai);
        Debug.Log("[MontageJeu] Barrière taille " + b.size + " longueur à l'échelle " + longueur);

        int parCote = Mathf.CeilToInt(DemiEnclos * 2f / longueur);
        float pas = DemiEnclos * 2f / parCote;

        for (int cote = 0; cote < 4; cote++)
        {
            for (int i = 0; i < parCote; i++)
            {
                float t = -DemiEnclos + pas * (i + 0.5f);

                // Laisser la porte de la bergerie ouverte (côté nord, au milieu).
                if (cote == 0 && Mathf.Abs(t) < 1.2f)
                {
                    continue;
                }

                Vector3 position;
                float angle;
                switch (cote)
                {
                    case 0: position = new Vector3(t, 0f, DemiEnclos); angle = 0f; break;
                    case 1: position = new Vector3(t, 0f, -DemiEnclos); angle = 0f; break;
                    case 2: position = new Vector3(DemiEnclos, 0f, t); angle = 90f; break;
                    default: position = new Vector3(-DemiEnclos, 0f, t); angle = 90f; break;
                }
                if (!selonX)
                {
                    angle += 90f;
                }

                GameObject piece = new GameObject("Barriere");
                piece.transform.SetParent(enclos.transform, false);
                piece.transform.position = position;
                piece.transform.rotation = Quaternion.Euler(0f, angle, 0f);
                GameObject modele = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModeleBarriere));
                modele.transform.SetParent(piece.transform, false);
                float e = echelle;
                modele.transform.localScale = selonX
                    ? new Vector3(e * pas / longueur, e, e)
                    : new Vector3(e, e, e * pas / longueur);
                Bounds bm = Limites(modele);
                modele.transform.position += position - new Vector3(bm.center.x, bm.min.y, bm.center.z);
            }
        }

        // Murs invisibles : le berger reste dans l'enclos.
        for (int cote = 0; cote < 4; cote++)
        {
            GameObject mur = new GameObject("MurInvisible");
            mur.transform.SetParent(enclos.transform, false);
            BoxCollider c = mur.AddComponent<BoxCollider>();
            bool nordSud = cote < 2;
            float signe = cote % 2 == 0 ? 1f : -1f;
            mur.transform.position = nordSud
                ? new Vector3(0f, 2f, signe * (DemiEnclos + 0.2f))
                : new Vector3(signe * (DemiEnclos + 0.2f), 2f, 0f);
            c.size = nordSud ? new Vector3(DemiEnclos * 2f + 1f, 4f, 0.4f) : new Vector3(0.4f, 4f, DemiEnclos * 2f + 1f);
        }
    }

    static Transform CreerBergerie(GameObject prefab)
    {
        GameObject bergerie = new GameObject("Bergerie");
        bergerie.transform.position = new Vector3(0f, 0f, DemiEnclos + 3.2f);
        bergerie.AddComponent<Bergerie>();

        Material bois = Matiere("Bergerie_Mur", new Color(0.62f, 0.2f, 0.16f));
        Material toit = Matiere("Bergerie_Toit", new Color(0.3f, 0.22f, 0.18f));
        Material blanc = Matiere("Bergerie_Blanc", new Color(0.95f, 0.93f, 0.88f));
        Material sombre = Matiere("Bergerie_Porte", new Color(0.12f, 0.08f, 0.06f));

        Transform t = bergerie.transform;
        Bloc("Murs", t, new Vector3(0f, 1.5f, 0f), new Vector3(7f, 3f, 4f), bois);
        Bloc("Toit_G", t, new Vector3(-1.9f, 3.7f, 0f), new Vector3(4.4f, 0.3f, 4.6f), toit, 32f);
        Bloc("Toit_D", t, new Vector3(1.9f, 3.7f, 0f), new Vector3(4.4f, 0.3f, 4.6f), toit, -32f);
        Bloc("Pignon", t, new Vector3(0f, 3.2f, -1.9f), new Vector3(2.6f, 2.6f, 0.2f), bois).transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Bloc("Porte", t, new Vector3(0f, 1.1f, -2.01f), new Vector3(2.2f, 2.2f, 0.05f), sombre);
        Bloc("Cadre_H", t, new Vector3(0f, 2.25f, -2.05f), new Vector3(2.5f, 0.15f, 0.08f), blanc);
        Bloc("Cadre_G", t, new Vector3(-1.2f, 1.1f, -2.05f), new Vector3(0.15f, 2.3f, 0.08f), blanc);
        Bloc("Cadre_D", t, new Vector3(1.2f, 1.1f, -2.05f), new Vector3(0.15f, 2.3f, 0.08f), blanc);

        GameObject porte = new GameObject("SortieMoutons");
        porte.transform.SetParent(t, false);
        porte.transform.position = new Vector3(0f, 0f, DemiEnclos + 0.8f);
        return porte.transform;
    }

    static void CreerDecor()
    {
        GameObject decor = new GameObject("Decor");
        Material foin = Matiere("Foin", new Color(0.93f, 0.78f, 0.35f));
        Material tronc = Matiere("Tronc", new Color(0.4f, 0.27f, 0.17f));
        Material feuilles = Matiere("Feuilles", new Color(0.22f, 0.5f, 0.22f));

        Vector3[] bottes = { new Vector3(-12f, 0.6f, 9f), new Vector3(-12.5f, 0.6f, 6.5f), new Vector3(12f, 0.6f, -8f) };
        foreach (Vector3 p in bottes)
        {
            GameObject botte = Bloc("BotteDeFoin", decor.transform, p, new Vector3(1.2f, 0.7f, 1.2f), foin, 90f, PrimitiveType.Cylinder);
            botte.transform.localRotation = Quaternion.Euler(90f, Random.Range(0f, 180f), 0f);
        }

        Vector3[] arbres = { new Vector3(-13f, 0f, -4f), new Vector3(13f, 0f, 5f), new Vector3(-8f, 0f, 14f), new Vector3(9f, 0f, 15f), new Vector3(14f, 0f, -14f) };
        foreach (Vector3 p in arbres)
        {
            Bloc("Tronc", decor.transform, p + new Vector3(0f, 1f, 0f), new Vector3(0.5f, 1f, 0.5f), tronc, 0f, PrimitiveType.Cylinder);
            Bloc("Feuillage", decor.transform, p + new Vector3(0f, 2.8f, 0f), new Vector3(2.6f, 2.4f, 2.6f), feuilles, 0f, PrimitiveType.Sphere);
        }
    }

    // --- Berger -----------------------------------------------------------------

    static GameObject CreerBerger()
    {
        GameObject berger = new GameObject("Berger");
        berger.transform.position = new Vector3(0f, 0.05f, -5f);

        CharacterController cc = berger.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);

        berger.AddComponent<Berger>();
        PoserModele(ModeleBerger, berger.transform, 1.8f);
        return berger;
    }

    // --- Règles et interface ----------------------------------------------------

    static Partie CreerPartie()
    {
        GameObject objet = new GameObject("Partie");
        Partie partie = objet.AddComponent<Partie>();

        GameObject canvasObjet = new GameObject("Interface");
        Canvas canvas = canvasObjet.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObjet.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Transform c = canvasObjet.transform;

        partie.texteSauts = Texte(c, "Points", new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(600f, 70f), 48, TextAnchor.UpperLeft);
        partie.texteVies = Texte(c, "Vies", new Vector2(1f, 1f), new Vector2(-40f, -30f), new Vector2(400f, 70f), 48, TextAnchor.UpperRight);
        partie.texteTemps = Texte(c, "Temps", new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(300f, 80f), 60, TextAnchor.UpperCenter);
        partie.texteMessage = Texte(c, "Message", new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(1200f, 100f), 64, TextAnchor.MiddleCenter);
        partie.texteMessage.color = new Color(1f, 0.92f, 0.4f);

        GameObject panneau = new GameObject("Panneau", typeof(RectTransform), typeof(Image));
        panneau.transform.SetParent(c, false);
        RectTransform rp = panneau.GetComponent<RectTransform>();
        rp.anchorMin = rp.anchorMax = new Vector2(0.5f, 0.5f);
        rp.sizeDelta = new Vector2(1150f, 760f);
        panneau.GetComponent<Image>().color = new Color(0.08f, 0.12f, 0.08f, 0.82f);
        partie.panneau = panneau;

        partie.titrePanneau = Texte(panneau.transform, "Titre", new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1000f, 110f), 90, TextAnchor.UpperCenter);
        partie.titrePanneau.color = new Color(1f, 0.92f, 0.6f);
        partie.textePanneau = Texte(panneau.transform, "Regle", new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(1050f, 560f), 36, TextAnchor.MiddleCenter);

        return partie;
    }

    static Text Texte(Transform parent, string nom, Vector2 ancre, Vector2 position, Vector2 taille, int corps, TextAnchor alignement)
    {
        GameObject g = new GameObject(nom, typeof(RectTransform), typeof(Text), typeof(Outline));
        g.transform.SetParent(parent, false);
        RectTransform r = g.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = ancre;
        r.pivot = ancre;
        r.anchoredPosition = position;
        r.sizeDelta = taille;

        Text t = g.GetComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = corps;
        t.alignment = alignement;
        t.color = Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.text = nom;

        Outline o = g.GetComponent<Outline>();
        o.effectColor = new Color(0f, 0f, 0f, 0.8f);
        o.effectDistance = new Vector2(2f, -2f);
        return t;
    }

    // --- Captures pour vérifier le rendu -----------------------------------------

    static string ArgumentApres(string nom)
    {
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == nom)
            {
                return args[i + 1];
            }
        }
        return null;
    }

    static void Captures(string dossier, GameObject prefab)
    {
        Directory.CreateDirectory(dossier);
        Camera camera = Camera.main;

        // Quelques moutons pour la photo, retirés ensuite.
        GameObject temporaire = new GameObject("Temporaire");
        Vector3[] places = { new Vector3(2f, 0f, -3f), new Vector3(-3f, 0f, 0f), new Vector3(4f, 0f, 3f), new Vector3(0f, 0f, 9.5f) };
        for (int i = 0; i < places.Length; i++)
        {
            GameObject m = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            m.transform.SetParent(temporaire.transform, false);
            m.transform.position = places[i];
            m.transform.rotation = Quaternion.Euler(0f, i * 90f, 0f);
        }

        Canvas canvas = GameObject.Find("Interface").GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 1f;
        Canvas.ForceUpdateCanvases();
        Photo(camera, Path.Combine(dossier, "jeu_accueil.png"));

        GameObject.Find("Panneau").SetActive(false);
        Canvas.ForceUpdateCanvases();
        Photo(camera, Path.Combine(dossier, "jeu.png"));

        // Vue de côté : le mouton à rotation 0 doit regarder vers la droite (+Z).
        GameObject cote = new GameObject("CameraCote");
        Camera cc = cote.AddComponent<Camera>();
        cote.transform.position = new Vector3(6f, 1.2f, -3f);
        cote.transform.LookAt(new Vector3(2f, 0.6f, -3f));
        canvas.worldCamera = null;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        Photo(cc, Path.Combine(dossier, "mouton_cote.png"));

        GameObject coteBerger = new GameObject("CameraBerger");
        Camera cb = coteBerger.AddComponent<Camera>();
        coteBerger.transform.position = new Vector3(0f, 1.4f, -1.5f);
        coteBerger.transform.LookAt(new Vector3(0f, 0.9f, -5f));
        Photo(cb, Path.Combine(dossier, "berger_face.png"));

        Object.DestroyImmediate(cote);
        Object.DestroyImmediate(coteBerger);
        Object.DestroyImmediate(temporaire);
        Debug.Log("[MontageJeu] Captures dans " + dossier);
    }

    public static void Photo(Camera camera, string chemin)
    {
        RenderTexture rt = new RenderTexture(1280, 720, 24);
        camera.targetTexture = rt;
        camera.Render();
        RenderTexture.active = rt;
        Texture2D image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        image.Apply();
        File.WriteAllBytes(chemin, image.EncodeToPNG());
        camera.targetTexture = null;
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(image);
    }
}
