using UnityEngine;
using UnityEngine.InputSystem;

// Le berger, joué au clavier.
// Il court dans l'enclos et saute par-dessus les moutons.
[RequireComponent(typeof(CharacterController))]
public class Berger : MonoBehaviour
{
    public float vitesse = 6f;
    public float hauteurSaut = 2.2f;
    public float gravite = -25f;
    public float dureeInvincible = 1.5f;

    public Partie partie;

    CharacterController controleur;
    Animation animations;
    Renderer[] rendus;

    float vitesseVerticale;
    Vector3 recul;
    float invincibleJusqua;

    // Nombre de moutons sautés pendant le saut en cours (pour le combo).
    int moutonsCeSaut;

    void Start()
    {
        controleur = GetComponent<CharacterController>();
        animations = GetComponentInChildren<Animation>();
        rendus = GetComponentsInChildren<Renderer>();
        Anim.Jouer(animations, "Idle_Neutral");
    }

    void Update()
    {
        if (partie != null && !partie.EnJeu)
        {
            Anim.Jouer(animations, "Idle_Neutral");
            return;
        }

        // Les touches sont repérées par leur place sur le clavier :
        // W et A sur un clavier QWERTY sont Z et Q sur un clavier AZERTY.
        Vector2 entree = Vector2.zero;
        Keyboard clavier = Keyboard.current;
        if (clavier != null)
        {
            if (clavier.wKey.isPressed || clavier.upArrowKey.isPressed) entree.y += 1f;
            if (clavier.sKey.isPressed || clavier.downArrowKey.isPressed) entree.y -= 1f;
            if (clavier.dKey.isPressed || clavier.rightArrowKey.isPressed) entree.x += 1f;
            if (clavier.aKey.isPressed || clavier.leftArrowKey.isPressed) entree.x -= 1f;
        }

        Vector3 deplacement = new Vector3(entree.x, 0f, entree.y);
        if (deplacement.sqrMagnitude > 1f)
        {
            deplacement.Normalize();
        }

        // Tourner le berger vers là où il court.
        if (deplacement.sqrMagnitude > 0.01f)
        {
            Quaternion voulu = Quaternion.LookRotation(deplacement);
            transform.rotation = Quaternion.Slerp(transform.rotation, voulu, 12f * Time.deltaTime);
        }

        bool auSol = controleur.isGrounded;
        if (auSol)
        {
            moutonsCeSaut = 0;
            if (vitesseVerticale < 0f)
            {
                vitesseVerticale = -2f;
            }
        }

        // Le saut.
        if (auSol && clavier != null && clavier.spaceKey.wasPressedThisFrame)
        {
            vitesseVerticale = Mathf.Sqrt(hauteurSaut * -2f * gravite);
        }

        vitesseVerticale += gravite * Time.deltaTime;
        recul = Vector3.Lerp(recul, Vector3.zero, 5f * Time.deltaTime);

        Vector3 mouvement = deplacement * vitesse + recul + Vector3.up * vitesseVerticale;
        controleur.Move(mouvement * Time.deltaTime);

        // Animation.
        if (!controleur.isGrounded)
        {
            Anim.Jouer(animations, "Roll");
        }
        else if (deplacement.sqrMagnitude > 0.01f)
        {
            Anim.Jouer(animations, "Run");
        }
        else
        {
            Anim.Jouer(animations, "Idle_Neutral");
        }

        // Clignoter pendant l'invincibilité.
        bool visible = Time.time >= invincibleJusqua || Mathf.Repeat(Time.time * 10f, 1f) > 0.5f;
        foreach (Renderer r in rendus)
        {
            r.enabled = visible;
        }
    }

    public bool EnLAir
    {
        get { return !controleur.isGrounded; }
    }

    // Appelé par la zone au-dessus du dos d'un mouton.
    public void SauteMouton(Mouton mouton)
    {
        if (!EnLAir || partie == null || !partie.EnJeu)
        {
            return;
        }

        moutonsCeSaut++;
        partie.MoutonSaute(moutonsCeSaut);
    }

    // Appelé quand le berger rentre dans le corps d'un mouton.
    public void Bouscule(Mouton mouton)
    {
        if (Time.time < invincibleJusqua || partie == null || !partie.EnJeu)
        {
            return;
        }

        invincibleJusqua = Time.time + dureeInvincible;

        Vector3 direction = transform.position - mouton.transform.position;
        direction.y = 0f;
        recul = direction.normalized * 8f;
        vitesseVerticale = 5f;

        partie.PerdreVie();
    }

    void OnTriggerEnter(Collider autre)
    {
        DosMouton dos = autre.GetComponent<DosMouton>();
        if (dos != null)
        {
            dos.Touche(this);
        }
    }

    void OnTriggerStay(Collider autre)
    {
        DosMouton dos = autre.GetComponent<DosMouton>();
        if (dos != null)
        {
            dos.Touche(this);
        }

        Mouton mouton = autre.GetComponent<Mouton>();
        if (mouton != null)
        {
            Bouscule(mouton);
        }
    }
}
