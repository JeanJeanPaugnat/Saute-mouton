using UnityEngine;

// La bergerie fait sortir des moutons pendant la partie, avec Instantiate.
// Plus le temps passe, plus il y a de moutons et plus ils courent vite.
public class Bergerie : MonoBehaviour
{
    public GameObject moutonPrefab;
    public Transform porte;
    public Partie partie;

    public float intervalle = 2.5f;
    public int moutonsAuDebut = 3;
    public int moutonsALaFin = 10;
    public float vitesseAuDebut = 2.5f;
    public float vitesseALaFin = 5f;

    float temps;
    int nombre;

    void Update()
    {
        if (partie == null || !partie.EnJeu)
        {
            return;
        }

        temps += Time.deltaTime;
        if (temps < intervalle)
        {
            return;
        }
        temps = 0f;

        float avancement = partie.Avancement;
        int maximum = Mathf.RoundToInt(Mathf.Lerp(moutonsAuDebut, moutonsALaFin, avancement));
        if (nombre >= maximum)
        {
            return;
        }

        // Le mouton sort par la porte et part vers un point au hasard du pré.
        Vector3 cible = new Vector3(Random.Range(-6f, 6f), 0f, Random.Range(-7f, 3f));
        Vector3 direction = cible - porte.position;
        direction.y = 0f;

        GameObject nouveau = Instantiate(moutonPrefab, porte.position, Quaternion.LookRotation(direction));
        nouveau.GetComponent<Mouton>().vitesse = Mathf.Lerp(vitesseAuDebut, vitesseALaFin, avancement);
        nombre++;
    }
}
