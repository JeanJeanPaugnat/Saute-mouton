using UnityEngine;

// Zone invisible au-dessus du dos d'un mouton.
// Le berger qui la traverse en l'air a fait un saute-mouton.
public class DosMouton : MonoBehaviour
{
    float pretA;
    Collider zone;

    void Start()
    {
        zone = GetComponent<Collider>();
    }

    public void Touche(Berger berger)
    {
        // Un même mouton ne compte qu'une fois par saut.
        if (Time.time < pretA || !berger.EnLAir)
        {
            return;
        }

        // Les pieds du berger doivent passer au-dessus du dos, pas à côté.
        if (berger.transform.position.y < zone.bounds.min.y - 0.2f)
        {
            return;
        }

        pretA = Time.time + 1f;
        berger.SauteMouton(GetComponentInParent<Mouton>());
    }
}
