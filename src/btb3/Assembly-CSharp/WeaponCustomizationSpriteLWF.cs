using UnityEngine;

public class WeaponCustomizationSpriteLWF : WeaponCustomizationSprite
{
	public WeaponID weaponID;

	protected override void Start()
	{
		if (!initialized)
		{
			mat = base.gameObject.GetComponent<Renderer>().material;
			if (mat == null)
			{
				Debug.LogError("Can't find material on " + base.gameObject.name);
			}
			mat.shader = (Shader)Resources.Load("LWFShaders/CustomizeSpriteShaderLWF");
			initialized = true;
			Texture2D texture2D = (Texture2D)Resources.Load(string.Concat("LWFSprites/Weapons/", weaponID, "/", weaponID, "LWF_gradient"));
			mat.SetTexture("_MainTex2", texture2D);
			gradientTexX = texture2D.width;
			gradientTexY = texture2D.height;
		}
	}

	public override void SetTextureScale(float newScale)
	{
		textureScale = newScale;
		float num = gradientTexX / (float)texture.width;
		float num2 = gradientTexY / (float)texture.height;
		mat.SetTextureScale("_MainTex3", new Vector2(textureScale * num, textureScale * num2));
	}

	public override void SetSkin(SkinID iSkin)
	{
		LWFSprite component = GetComponent<LWFSprite>();
		if (!component.IsInitialized())
		{
			component.Initialize();
		}
		if (mat == null)
		{
			Start();
		}
		else
		{
			Material material = base.gameObject.GetComponent<Renderer>().material;
			if (material != mat)
			{
				Debug.Log("Material is new, will re-initialize.");
				initialized = false;
				Start();
			}
		}
		if (iSkin == SkinID.None)
		{
			mat.SetFloat("_UseGradient", 0f);
			return;
		}
		mat.SetFloat("_UseGradient", 1f);
		currentSkin = iSkin;
		texture = GHTool.GetSkinFrom(iSkin);
		if (texture == null)
		{
			Debug.LogError("Can't find skin texture " + iSkin);
			return;
		}
		if (GameModel.isTestMode)
		{
			Debug.Log("Settign texture to: " + iSkin);
		}
		mat.SetTexture("_MainTex3", texture);
		float num = gradientTexX / (float)texture.width;
		float num2 = gradientTexY / (float)texture.height;
		mat.SetTextureScale("_MainTex3", new Vector2(textureScale * num, textureScale * num2));
	}
}
