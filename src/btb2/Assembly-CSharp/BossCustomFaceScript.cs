using System.Collections;
using System.IO;
using UnityEngine;

public class BossCustomFaceScript : MonoBehaviour
{
	private void Start()
	{
		if (GameModel.instance.playerInfo.customBossFace != null)
		{
			base.renderer.material.mainTexture = GameModel.instance.playerInfo.customBossFace;
		}
		else if (File.Exists(GameModel.instance.playerInfo.CUSTOM_FACE_PATH))
		{
			StartCoroutine(ConvertToTexture());
		}
		else
		{
			MonoBehaviour.print("NO TEXTURE OR PNG :(");
		}
	}

	public void RefreshFaceTexture()
	{
		if (GameModel.instance.playerInfo.customBossFace != null)
		{
			base.renderer.material.mainTexture = GameModel.instance.playerInfo.customBossFace;
		}
	}

	private IEnumerator ConvertToTexture()
	{
		WWW www = new WWW("file://" + GameModel.instance.playerInfo.CUSTOM_FACE_PATH);
		yield return www;
		if (www.error != null)
		{
			MonoBehaviour.print("ERROR : " + www.error);
			yield break;
		}
		Texture2D tempTexture = www.texture;
		int width = tempTexture.width;
		int height = tempTexture.height;
		Texture2D loadedTexture = new Texture2D(width, height, TextureFormat.RGBA32, mipmap: false);
		www.LoadImageIntoTexture(loadedTexture);
		www.Dispose();
		Object.Destroy(tempTexture);
		GameModel.instance.playerInfo.SetCustomFace(loadedTexture);
		base.renderer.material.mainTexture = GameModel.instance.playerInfo.customBossFace;
	}
}
