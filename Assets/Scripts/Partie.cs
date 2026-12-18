using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Les règles de la partie : le temps, les points, les vies, et l'écran de fin.
public class Partie : MonoBehaviour
{
    public enum Etat { Accueil, EnJeu, Victoire, Defaite }

    public int objectif = 15;
    public int vies = 3;
    public float duree = 90f;

    public Text texteSauts;
    public Text texteVies;
    public Text texteTemps;
    public Text texteMessage;
    public GameObject panneau;
    public Text titrePanneau;
    public Text textePanneau;

    Etat etat = Etat.Accueil;
    int points;
    float tempsRestant;
    float messageJusqua;

    public bool EnJeu
    {
        get { return etat == Etat.EnJeu; }
    }

    public Etat EtatActuel { get { return etat; } }
    public int Points { get { return points; } }
    public int Vies { get { return vies; } }

    // De 0 au début à 1 à la fin du temps.
    public float Avancement
    {
        get { return 1f - tempsRestant / duree; }
    }

    void Start()
    {
        tempsRestant = duree;
        Time.timeScale = 0f;

        titrePanneau.text = "Saute-mouton";
        textePanneau.text =
            "Les moutons s'échappent de la bergerie !\n" +
            "Saute par-dessus pour marquer des points.\n" +
            "Plusieurs moutons dans le même saut = combo !\n" +
            "Ne te fais pas bousculer : tu as " + vies + " vies.\n\n" +
            objectif + " points en " + Mathf.RoundToInt(duree) + " secondes pour gagner.\n\n" +
            "ZQSD ou flèches : courir    Espace : sauter\n\n" +
            "Appuie sur Espace pour commencer";
        panneau.SetActive(true);
        texteMessage.text = "";
        MettreAJourInterface();
    }

    void Update()
    {
        Keyboard clavier = Keyboard.current;

        if (etat == Etat.Accueil)
        {
            if (clavier != null && clavier.spaceKey.wasPressedThisFrame)
            {
                etat = Etat.EnJeu;
                panneau.SetActive(false);
                Time.timeScale = 1f;
                AfficherMessage("C'est parti !");
            }
            return;
        }

        if (etat != Etat.EnJeu)
        {
            if (clavier != null && clavier.rKey.wasPressedThisFrame)
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            return;
        }

        tempsRestant -= Time.deltaTime;
        if (tempsRestant <= 0f)
        {
            tempsRestant = 0f;
            Terminer(false, "Le temps est écoulé...");
        }

        if (Time.time > messageJusqua)
        {
            texteMessage.text = "";
        }

        MettreAJourInterface();
    }

    // combo = combien de moutons pendant ce même saut (1, 2, 3...).
    public void MoutonSaute(int combo)
    {
        points += combo;

        if (combo >= 2)
        {
            AfficherMessage("Combo x" + combo + " !  +" + combo);
        }
        else
        {
            AfficherMessage("Saute-mouton !  +1");
        }

        MettreAJourInterface();

        if (points >= objectif)
        {
            Terminer(true, "Tous les moutons sont sautés !");
        }
    }

    public void PerdreVie()
    {
        vies--;
        AfficherMessage("Bousculé !  -1 vie");
        MettreAJourInterface();

        if (vies <= 0)
        {
            Terminer(false, "Les moutons t'ont renversé...");
        }
    }

    void Terminer(bool gagne, string raison)
    {
        etat = gagne ? Etat.Victoire : Etat.Defaite;
        Time.timeScale = 0f;

        texteMessage.text = "";
        titrePanneau.text = gagne ? "Victoire !" : "Perdu !";
        titrePanneau.color = gagne ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.4f, 0.35f);
        textePanneau.text = raison + "\n\nPoints : " + points + " / " + objectif + "\n\nAppuie sur R pour rejouer";
        panneau.SetActive(true);
        MettreAJourInterface();
    }

    void AfficherMessage(string message)
    {
        texteMessage.text = message;
        messageJusqua = Time.time + 1.2f;
    }

    void MettreAJourInterface()
    {
        texteSauts.text = "Points : " + points + " / " + objectif;
        texteVies.text = "Vies : " + Mathf.Max(vies, 0);
        int secondes = Mathf.CeilToInt(tempsRestant);
        texteTemps.text = (secondes / 60) + ":" + (secondes % 60).ToString("00");
        texteTemps.color = tempsRestant < 10f ? new Color(1f, 0.4f, 0.35f) : Color.white;
    }
}
