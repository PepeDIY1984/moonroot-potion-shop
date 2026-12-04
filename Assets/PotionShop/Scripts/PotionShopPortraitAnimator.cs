using UnityEngine;
using UnityEngine.UI;

public sealed class PotionShopPortraitAnimator : MonoBehaviour
{
    private Image portrait;
    private Image mouthPatch;
    private Image mouth;
    private readonly Image[] eyePatches = new Image[2];
    private readonly Image[] eyelids = new Image[2];
    private RectTransform mouthRect;
    private bool speaking;
    private float nextBlink;
    private float blink;
    private string characterKey;
    private Vector2 mouthPosition = new Vector2(.53f, .40f);
    private Sprite circleSprite;

    public void Initialize(Image target)
    {
        portrait = target;
        circleSprite = MakeCircleSprite();
        mouthPatch = CreateOverlay("Mouth skin", new Color32(235, 193, 165, 255), new Vector2(.53f, .40f), new Vector2(22f, 14f));
        mouth = CreateOverlay("Talking mouth", new Color32(91, 48, 47, 255), new Vector2(.53f, .40f), new Vector2(6f, 3f));
        mouthRect = mouth.rectTransform;
        for (var i = 0; i < 2; i++)
        {
            var x = i == 0 ? .40f : .63f;
            eyePatches[i] = CreateOverlay("Blink skin " + i, new Color32(235, 193, 165, 0), new Vector2(x, .57f), new Vector2(21f, 12f));
            eyelids[i] = CreateOverlay("Closed eyelid " + i, new Color32(92, 63, 53, 0), new Vector2(x, .57f), new Vector2(15f, 2f));
        }
        ScheduleBlink();
    }

    public static Sprite CreateFacePortrait(string key, Texture2D texture)
    {
        if (texture == null || !texture.isReadable) return null;
        Rect crop;
        switch (key)
        {
            case "Customer_MushroomWitch": crop = new Rect(330, 1000, 430, 440); break;
            case "Customer_ForestRanger": crop = new Rect(370, 1030, 380, 410); break;
            case "Customer_Grandmother": crop = new Rect(370, 1010, 410, 430); break;
            default: crop = new Rect(350, 1000, 410, 440); break;
        }
        if (crop.xMax > texture.width || crop.yMax > texture.height) return null;
        return Sprite.Create(texture, crop, new Vector2(.5f, .5f), 256f, 0, SpriteMeshType.Tight);
    }

    public void SetCharacter(string key)
    {
        characterKey = key;
        var skin = new Color32(235, 193, 165, 255);
        var eyeA = new Vector2(.40f, .57f);
        var eyeB = new Vector2(.63f, .57f);
        var mouthAt = new Vector2(.53f, .40f);
        if (key == "Customer_MushroomWitch")
        {
            skin = new Color32(168, 197, 119, 255); eyeA = new Vector2(.39f, .57f); eyeB = new Vector2(.65f, .57f); mouthAt = new Vector2(.52f, .40f);
        }
        else if (key == "Customer_ForestRanger")
        {
            skin = new Color32(229, 190, 160, 255); eyeA = new Vector2(.46f, .58f); eyeB = new Vector2(.64f, .59f); mouthAt = new Vector2(.61f, .40f);
        }
        else if (key == "Customer_Grandmother")
        {
            skin = new Color32(226, 190, 166, 255); eyeA = new Vector2(.43f, .58f); eyeB = new Vector2(.63f, .58f); mouthAt = new Vector2(.55f, .40f);
        }
        mouthPosition = mouthAt;
        Configure(mouthPatch, mouthAt, skin);
        Configure(mouth, mouthAt, new Color32(91, 48, 47, 255));
        Configure(eyePatches[0], eyeA, new Color32(skin.r, skin.g, skin.b, 0));
        Configure(eyePatches[1], eyeB, new Color32(skin.r, skin.g, skin.b, 0));
        Configure(eyelids[0], eyeA, new Color32(92, 63, 53, 0));
        Configure(eyelids[1], eyeB, new Color32(92, 63, 53, 0));
    }

    public void SetSpeaking(bool value) { speaking = value; }

    private void Update()
    {
        if (portrait == null || portrait.sprite == null) return;
        PlaceOnFace(mouthPatch, mouthPosition.x, mouthPosition.y);
        PlaceOnFace(mouth, mouthPosition.x, mouthPosition.y);
        var mouthOpen = speaking ? .2f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 10f)) * 8f : 2f;
        mouthRect.sizeDelta = new Vector2(speaking ? 8f : 5f, mouthOpen);
        if (Time.unscaledTime >= nextBlink && blink <= 0f) blink = 1f;
        blink = Mathf.MoveTowards(blink, 0f, Time.unscaledDeltaTime * 12f);
        for (var i = 0; i < 2; i++)
        {
            var patch = eyePatches[i];
            var line = eyelids[i];
            var pos = EyePosition(i);
            PlaceOnFace(patch, pos.x, pos.y);
            PlaceOnFace(line, pos.x, pos.y);
            var pc = patch.color; pc.a = blink; patch.color = pc;
            var lc = line.color; lc.a = blink; line.color = lc;
        }
        if (blink > 0f && nextBlink < Time.unscaledTime) ScheduleBlink();
    }

    private void ScheduleBlink() { nextBlink = Time.unscaledTime + Random.Range(3.0f, 5.5f); }
    private Vector2 EyePosition(int index)
    {
        if (characterKey == "Customer_ForestRanger") return new Vector2(index == 0 ? .46f : .64f, index == 0 ? .58f : .59f);
        if (characterKey == "Customer_Grandmother") return new Vector2(index == 0 ? .43f : .63f, .58f);
        if (characterKey == "Customer_MushroomWitch") return new Vector2(index == 0 ? .39f : .65f, .57f);
        return new Vector2(index == 0 ? .40f : .63f, .57f);
    }

    private Image CreateOverlay(string name, Color color, Vector2 facePosition, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(portrait.transform, false);
        var image = go.GetComponent<Image>(); image.sprite = circleSprite; image.color = color; image.raycastTarget = false;
        image.rectTransform.sizeDelta = size;
        PlaceOnFace(image, facePosition.x, facePosition.y);
        return image;
    }

    private void Configure(Image image, Vector2 pos, Color color)
    {
        if (image == null) return;
        image.color = color;
        PlaceOnFace(image, pos.x, pos.y);
    }

    private void PlaceOnFace(Image image, float x, float y)
    {
        if (portrait == null || portrait.sprite == null) return;
        var rt = (RectTransform)portrait.transform;
        var aspect = portrait.sprite.rect.width / portrait.sprite.rect.height;
        var container = rt.rect.width / Mathf.Max(1f, rt.rect.height);
        var widthFraction = aspect < container ? aspect / container : 1f;
        var heightFraction = aspect < container ? 1f : container / aspect;
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(.5f + (x - .5f) * widthFraction, .5f + (y - .5f) * heightFraction);
        image.rectTransform.anchoredPosition = Vector2.zero;
    }

    private Sprite MakeCircleSprite()
    {
        const int size = 32;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var dx = (x + .5f - size * .5f) / (size * .5f - 1f);
                var dy = (y + .5f - size * .5f) / (size * .5f - 1f);
                var a = Mathf.Clamp01((1f - Mathf.Sqrt(dx * dx + dy * dy)) * 5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f);
    }

    private void OnDestroy()
    {
        if (circleSprite != null)
        {
            var texture = circleSprite.texture;
            Destroy(circleSprite);
            if (texture != null) Destroy(texture);
        }
    }
}
