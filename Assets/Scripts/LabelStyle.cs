using UnityEngine;
using TMPro;

// Style commun des labels "monde" (trophees du musee, coffre a canard...) :
// contour noir + ombre portee, pour rester lisibles par-dessus n'importe quel decor.
// Centralise ici pour que tous ces libelles partagent EXACTEMENT le meme rendu.
public static class LabelStyle
{
    public static void ApplyReadability(TMP_Text tmp)
    {
        if (tmp == null || tmp.font == null) return;
        var mat = tmp.fontMaterial;
        if (mat == null) return;

        mat.EnableKeyword(ShaderUtilities.Keyword_Outline);
        mat.SetColor(ShaderUtilities.ID_OutlineColor, Color.black);
        mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.25f);

        mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.9f));
        mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.6f);
        mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.6f);
        mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.3f);
        mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.3f);
    }
}
