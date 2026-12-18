using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Joue une partie toute seule avec un clavier simulé, et vérifie le barème.
// Menu : Saute-mouton > Vérifier le jeu (résultat dans la Console).
public static class VerificationJeu
{
    const string Cle = "VerificationJeu.EnCours";

    static Keyboard clavier;
    static int etape;
    static float debutEtape;
    static float debut;
    static float valeur;
    static Mouton moutonTest;
    static readonly List<string> echecs = new List<string>();
    static string dossierCaptures;

    [MenuItem("Saute-mouton/Vérifier le jeu")]
    public static void Lancer()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Jeu.unity");
        SessionState.SetBool(Cle, true);
        SessionState.SetString(Cle + ".captures", Argument("-captures") ?? "");
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Brancher()
    {
        if (SessionState.GetBool(Cle, false))
        {
            EditorApplication.update += Tick;
        }
    }

    static void Verifier(bool ok, string quoi)
    {
        Debug.Log("[Verif] " + (ok ? "OK     " : "ECHEC  ") + quoi);
        if (!ok)
        {
            echecs.Add(quoi);
        }
    }

    static void Appuyer(params Key[] touches)
    {
        InputSystem.QueueStateEvent(clavier, new KeyboardState(touches));
    }

    static void Relacher()
    {
        InputSystem.QueueStateEvent(clavier, new KeyboardState());
    }

    static void Suivante()
    {
        etape++;
        debutEtape = Time.realtimeSinceStartup;
    }

    static float Depuis
    {
        get { return Time.realtimeSinceStartup - debutEtape; }
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying)
        {
            return;
        }

        Partie partie = Object.FindFirstObjectByType<Partie>();
        Berger berger = Object.FindFirstObjectByType<Berger>();

        if (clavier == null)
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            clavier = InputSystem.AddDevice<Keyboard>("ClavierDeTest");
            dossierCaptures = SessionState.GetString(Cle + ".captures", "");
            debut = Time.realtimeSinceStartup;
            debutEtape = debut;
            etape = 0;
        }

        if (Time.realtimeSinceStartup - debut > 90f)
        {
            Verifier(false, "le test a duré trop longtemps (étape " + etape + ")");
            Finir();
            return;
        }

        switch (etape)
        {
            case 0: // Écran d'accueil.
                if (Depuis < 1.5f) return;
                Verifier(partie.EtatActuel == Partie.Etat.Accueil && partie.panneau.activeSelf, "écran d'accueil affiché avec la règle");
                Capture("verif_accueil.png");
                Appuyer(Key.Space);
                Suivante();
                break;

            case 1:
                if (Depuis < 0.2f) return;
                Relacher();
                Suivante();
                break;

            case 2:
                if (Depuis < 0.5f) return;
                Verifier(partie.EnJeu && !partie.panneau.activeSelf, "Espace lance la partie");
                valeur = berger.transform.position.z;
                Appuyer(Key.W); // Z sur un clavier AZERTY.
                Suivante();
                break;

            case 3: // Déplacement au clavier.
                if (Depuis < 1f) return;
                Relacher();
                Verifier(berger.transform.position.z - valeur > 2f,
                    "Z/W fait avancer le berger (" + (berger.transform.position.z - valeur).ToString("0.0") + " m)");
                valeur = berger.transform.position.x;
                Appuyer(Key.D);
                Suivante();
                break;

            case 4:
                if (Depuis < 0.5f) return;
                Relacher();
                Verifier(berger.transform.position.x - valeur > 1f, "D fait aller le berger à droite");
                Suivante();
                break;

            case 5: // Saut.
                if (Depuis < 0.3f) return;
                valeur = 0f;
                Appuyer(Key.Space);
                Suivante();
                break;

            case 6:
                valeur = Mathf.Max(valeur, berger.transform.position.y);
                if (Depuis > 0.1f) Relacher();
                if (Depuis < 0.8f) return;
                Verifier(valeur > 1.2f, "Espace fait sauter le berger (" + valeur.ToString("0.0") + " m)");
                Suivante();
                break;

            case 7: // Instantiate : des moutons sortent de la bergerie.
                Mouton[] moutons = Object.FindObjectsByType<Mouton>(FindObjectsSortMode.None);
                if (moutons.Length == 0 && Depuis < 8f) return;
                Verifier(moutons.Length > 0, "la bergerie fait apparaître des moutons (" + moutons.Length + ")");
                if (moutons.Length == 0) { Finir(); return; }
                moutonTest = moutons[0];
                moutonTest.vitesse = 0f;
                Suivante();
                break;

            case 8: // Collision : bousculé par un mouton.
                if (Depuis < 0.5f) return;
                valeur = partie.Vies;
                moutonTest.transform.position = new Vector3(berger.transform.position.x, 0f, berger.transform.position.z);
                Suivante();
                break;

            case 9:
                if (Depuis < 0.4f) return;
                Verifier(partie.Vies == valeur - 1, "toucher un mouton fait perdre une vie (" + partie.Vies + ")");
                Capture("verif_bouscule.png");
                moutonTest.transform.position = new Vector3(-7f, 0f, -7f);
                Suivante();
                break;

            case 10: // Saute-mouton : passer au-dessus du dos.
                if (Depuis < 2f) return;
                valeur = partie.Points;
                Appuyer(Key.Space);
                Suivante();
                break;

            case 11:
                if (Depuis > 0.1f) Relacher();
                if (Depuis < 0.3f) return;
                moutonTest.transform.position = new Vector3(berger.transform.position.x, 0f, berger.transform.position.z);
                Suivante();
                break;

            case 12:
                if (Depuis < 0.15f) return;
                moutonTest.transform.position = new Vector3(-7f, 0f, -7f);
                Verifier(partie.Points == valeur + 1, "sauter par-dessus un mouton donne un point (" + partie.Points + ")");
                Verifier(partie.Vies == 2, "le saut au-dessus ne fait pas perdre de vie (" + partie.Vies + ")");
                Capture("verif_saute.png");
                Suivante();
                break;

            case 13: // Se faire bousculer jusqu'à perdre.
            case 14:
                if (Depuis < 1.8f) return;
                moutonTest.transform.position = new Vector3(berger.transform.position.x, 0f, berger.transform.position.z);
                Suivante();
                break;

            case 15:
                if (Depuis < 0.5f) return;
                Verifier(partie.EtatActuel == Partie.Etat.Defaite && partie.panneau.activeSelf && partie.titrePanneau.text == "Perdu !",
                    "à 0 vie, l'écran « Perdu ! » s'affiche (état " + partie.EtatActuel + ")");
                Capture("verif_fin.png");
                Appuyer(Key.R);
                Suivante();
                break;

            case 16:
                if (Depuis < 0.2f) return;
                Relacher();
                Suivante();
                break;

            case 17:
                if (Depuis < 1f) return;
                Verifier(partie != null && partie.EtatActuel == Partie.Etat.Accueil && partie.Vies == 3, "R relance une partie");
                Finir();
                break;
        }
    }

    static void Capture(string nom)
    {
        if (string.IsNullOrEmpty(dossierCaptures))
        {
            return;
        }

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        Camera camera = Camera.main;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 0.5f;
        Canvas.ForceUpdateCanvases();
        MontageJeu.Photo(camera, System.IO.Path.Combine(dossierCaptures, nom));
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.worldCamera = null;
    }

    static void Finir()
    {
        EditorApplication.update -= Tick;
        SessionState.EraseBool(Cle);
        Debug.Log(echecs.Count == 0 ? "[Verif] TOUT EST BON" : "[Verif] " + echecs.Count + " ECHEC(S)");

        if (Application.isBatchMode)
        {
            EditorApplication.Exit(echecs.Count == 0 ? 0 : 1);
        }
        else
        {
            EditorApplication.ExitPlaymode();
        }
    }

    static string Argument(string nom)
    {
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == nom) return args[i + 1];
        }
        return null;
    }
}
