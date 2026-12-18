using UnityEngine;

public class WeaponCustomizationSprite : MonoBehaviour
{
	protected Texture texture;

	protected Material mat;

	protected SkinID currentSkin;

	protected bool initialized;

	protected float gradientTexX;

	protected float gradientTexY;

	protected float textureScale = 1f;

	protected virtual void Start()
	{
		if (!initialized)
		{
			mat = base.gameObject.GetComponent<Renderer>().material;
			if (mat == null)
			{
				Debug.LogError("Can't find material on " + base.gameObject.name);
			}
			initialized = true;
			Texture2D texture2D = (Texture2D)mat.GetTexture("_MainTex");
			gradientTexX = texture2D.width;
			gradientTexY = texture2D.height;
		}
	}

	public virtual void SetTextureScale(float newScale)
	{
		textureScale = newScale;
		float num = gradientTexX / (float)texture.width;
		float num2 = gradientTexY / (float)texture.height;
		mat.SetTextureScale("_MainTex2", new Vector2(textureScale * num, textureScale * num2));
	}

	public virtual void SetSkin(SkinID iSkin)
	{
		if (iSkin == SkinID.None)
		{
			GetComponent<Renderer>().enabled = false;
			return;
		}
		GetComponent<Renderer>().enabled = true;
		currentSkin = iSkin;
		texture = GHTool.GetSkinFrom(iSkin);
		if (texture == null)
		{
			Debug.LogError("Can't find skin texture " + iSkin);
			return;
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
				initialized = false;
				Start();
			}
		}
		if (GameModel.isTestMode)
		{
			Debug.Log("Settign texture to: " + iSkin);
		}
		mat.SetTexture("_MainTex2", texture);
		float num = gradientTexX / (float)texture.width;
		float num2 = gradientTexY / (float)texture.height;
		mat.SetTextureScale("_MainTex2", new Vector2(textureScale * num, textureScale * num2));
	}
}
