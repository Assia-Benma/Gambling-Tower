using UnityEditor;
using UnityEngine;

sealed class PlayerPortraitImporter : AssetPostprocessor
{
    void OnPostprocessTexture(Texture2D texture)
    {
        if(!assetPath.StartsWith("Assets/GamblingTower/Resources/Tour/Art/Expressions/")) return;
        var pixels=texture.GetPixels32();
        for(int i=0;i<pixels.Length;i++)
        {
            float x=(i%texture.width+.5f)/texture.width-.5f;
            float y=(i/texture.width+.5f)/texture.height-.5f;
            var p=pixels[i];
            if(x*x+y*y>.47f*.47f && p.r>220 && p.g>220 && p.b>220) pixels[i].a=0;
        }
        texture.SetPixels32(pixels);
        texture.Apply();
    }
}
