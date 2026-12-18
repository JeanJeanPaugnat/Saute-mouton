using UnityEngine;

// La caméra suit le berger de haut, sans tourner avec lui.
public class CameraSuivi : MonoBehaviour
{
    public Transform cible;
    public Vector3 decalage = new Vector3(0f, 11f, -10f);
    public float douceur = 5f;

    void LateUpdate()
    {
        if (cible == null)
        {
            return;
        }

        Vector3 voulu = cible.position + decalage;
        transform.position = Vector3.Lerp(transform.position, voulu, douceur * Time.unscaledDeltaTime);
        transform.LookAt(cible.position + Vector3.up * 1f);
    }
}
