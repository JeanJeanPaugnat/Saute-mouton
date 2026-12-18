using UnityEngine;

// Petit outil pour jouer les animations des modèles Quaternius.
// Les clips importés ont des noms longs ("AnimalArmature|...|Run") :
// on cherche celui dont le nom finit par le mot voulu.
public static class Anim
{
    public static void Jouer(Animation animation, string nom, float fondu = 0.15f)
    {
        if (animation == null)
        {
            return;
        }

        foreach (AnimationState etat in animation)
        {
            if (etat.name.EndsWith(nom))
            {
                if (!animation.IsPlaying(etat.name))
                {
                    etat.wrapMode = WrapMode.Loop;
                    animation.CrossFade(etat.name, fondu);
                }
                return;
            }
        }
    }
}
