using UnityEngine;

public class PotionShopInteractable : MonoBehaviour
{
    public string prompt = "Examinar";
    public string speaker = "Mira · aprendiz del bosque";
    [TextArea(2, 6)] public string dialogue = "";
    public string portraitResource;

    public void Interact()
    {
        if (PotionShopUI.Instance != null)
            PotionShopUI.Instance.Show(speaker, dialogue, portraitResource);
    }
}
