using UnityEngine;

public class Generateur : MonoBehaviour
{
    public GameObject bonus;
    public GameObject danger;
    public float intervalle = 2f;
    public float demiTaille = 8f;

    float temps;

    void Update()
    {
        temps = temps + Time.deltaTime;
        if(temps < intervalle){
            return;
        }

        temps = 0f;
    }
}
