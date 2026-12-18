using UnityEngine;

// Un mouton qui court dans l'enclos.
// Quand il arrive près d'une barrière, il repart dans une autre direction.
public class Mouton : MonoBehaviour
{
    public float vitesse = 3f;
    public float demiTailleEnclos = 9f;

    Animation animations;

    void Start()
    {
        animations = GetComponentInChildren<Animation>();
        Anim.Jouer(animations, "Run", 0f);
    }

    void Update()
    {
        transform.position += transform.forward * vitesse * Time.deltaTime;

        Vector3 p = transform.position;
        bool dehors = Mathf.Abs(p.x) > demiTailleEnclos || Mathf.Abs(p.z) > demiTailleEnclos;

        // Ne se retourner que s'il va encore vers l'extérieur.
        if (dehors && Vector3.Dot(transform.forward, p) > 0f)
        {
            Vector3 cible = new Vector3(
                Random.Range(-demiTailleEnclos * 0.6f, demiTailleEnclos * 0.6f),
                0f,
                Random.Range(-demiTailleEnclos * 0.6f, demiTailleEnclos * 0.6f));
            Vector3 direction = cible - p;
            direction.y = 0f;
            transform.rotation = Quaternion.LookRotation(direction);
        }
    }
}
