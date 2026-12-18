using System.Collections;
using System.Linq;
using UnityEngine;

public class ScratcherScript : MonoBehaviour
{
	public delegate void FullyScratchedCallback(ScratcherScript iScratchScript);

	public delegate bool CanIScratch(ScratcherScript iScratchScript);

	public delegate void FirstScratchCallback(ScratcherScript iScratchScript);

	private Material scratchMat;

	private int initialPixelCount;

	public Camera viewCamera;

	private Texture2D tex;

	public tk2dSprite bgSprite;

	public tk2dSprite prizeSprite;

	public GHSpriteText prizeAmount;

	public GameObject coinGameObject;

	private RewardID prizeId;

	private float percentErased;

	private bool doneScratching;

	private bool canScratch;

	public FullyScratchedCallback fullyScratchedCallback;

	public CanIScratch canIScratch;

	public FirstScratchCallback firstScratchCallback;

	private Texture2D originalTexture;

	private bool needToApply;

	private float colliderDiameter;

	private float scale;

	private void Start()
	{
		scratchMat = base.gameObject.GetComponent<Renderer>().material;
		originalTexture = (Texture2D)scratchMat.mainTexture;
		tex = new Texture2D(scratchMat.mainTexture.width, scratchMat.mainTexture.height);
		tex.SetPixels(originalTexture.GetPixels());
		tex.Apply();
		initialPixelCount = (from color in tex.GetPixels()
			where color.a >= 0f
			select color.a).Count();
		viewCamera = HUD.instance.hudCamera;
		if (coinGameObject != null)
		{
			coinGameObject.SetActive(value: false);
		}
		prizeAmount.gameObject.SetActive(value: false);
		colliderDiameter = ((SphereCollider)base.gameObject.GetComponent<Collider>()).radius * 2f;
		scale = (float)tex.width / colliderDiameter;
		if (!GameModel.IsLowEndDevice())
		{
			StartCoroutine(TextureApplyLoop());
		}
	}

	private IEnumerator TextureApplyLoop()
	{
		while (true)
		{
			yield return new WaitForSeconds(0.1f);
			if (needToApply)
			{
				tex.Apply();
				scratchMat.mainTexture = tex;
				needToApply = false;
			}
		}
	}

	public void SetPrizeSprite(string iSprite)
	{
		prizeSprite.SetSprite(iSprite);
	}

	public void SetPrizeAmount(int iAmount)
	{
		prizeAmount.gameObject.SetActive(value: true);
		prizeAmount.Text = string.Empty + iAmount;
	}

	public void ShowGrandPrize()
	{
		prizeSprite.gameObject.SetActive(value: false);
		prizeAmount.gameObject.SetActive(value: false);
		coinGameObject.SetActive(value: true);
	}

	public void ResetScratch()
	{
		tex = new Texture2D(scratchMat.mainTexture.width, scratchMat.mainTexture.height);
		tex.SetPixels(originalTexture.GetPixels());
		tex.Apply();
		scratchMat.mainTexture = tex;
		GetComponent<Renderer>().material.color = new Color(1f, 1f, 1f, 1f);
		doneScratching = false;
		canScratch = false;
		percentErased = 0f;
		prizeSprite.gameObject.SetActive(value: true);
		prizeAmount.gameObject.SetActive(value: false);
		coinGameObject.SetActive(value: false);
	}

	private void SetPixelToClear(float iX, float iY)
	{
		if (!(iX <= 0f) && !(iX > (float)tex.width) && !(iY <= 0f) && !(iY > (float)tex.height))
		{
			tex.SetPixel((int)iX, (int)iY, Color.clear);
		}
	}

	private void Update()
	{
		if (!Input.mousePresent)
		{
			return;
		}
		if (Input.GetMouseButton(0) || Input.GetMouseButtonDown(0))
		{
			Vector3 vector = viewCamera.ScreenToWorldPoint(Input.mousePosition);
			Vector3 position = base.gameObject.transform.position;
			Vector3 vector2 = vector - position;
			vector2.Scale(new Vector3(scale, scale, 1f));
			vector2.x += (float)tex.width / 2f;
			vector2.y += (float)tex.height / 2f;
			if (vector2.x <= 0f || vector2.x > (float)tex.width || vector2.y <= 0f || vector2.y > (float)tex.height)
			{
				return;
			}
			if (canIScratch != null)
			{
				canScratch = canIScratch(this);
				if (!canScratch)
				{
					return;
				}
			}
			if (firstScratchCallback != null && percentErased <= 0f)
			{
				firstScratchCallback(this);
			}
			if (GameModel.IsLowEndDevice())
			{
				if (!doneScratching)
				{
					StartCoroutine("FadePad");
					percentErased = 100f;
					doneScratching = true;
					if (fullyScratchedCallback != null)
					{
						fullyScratchedCallback(this);
					}
				}
				return;
			}
			int num = 5;
			int num2 = num * num;
			for (int i = -1 * num; i < num; i++)
			{
				for (int j = -1 * num; j < num; j++)
				{
					if (i * i + j * j < num2)
					{
						SetPixelToClear((int)vector2.x + i, (int)vector2.y + j);
					}
				}
			}
			needToApply = true;
			int num3 = (from color in tex.GetPixels()
				where color.a <= 0f
				select color.a).Count();
			percentErased = (float)num3 / (float)initialPixelCount * 100f;
		}
		if (Input.GetMouseButtonUp(0) && !doneScratching && percentErased > 50f)
		{
			doneScratching = true;
			if (fullyScratchedCallback != null)
			{
				fullyScratchedCallback(this);
			}
		}
	}

	private IEnumerator FadePad()
	{
		int iterations = 8;
		for (int i = 0; i < iterations; i++)
		{
			GetComponent<Renderer>().material.color = new Color(1f, 1f, 1f, 1f - (float)i / ((float)iterations - 1f));
			yield return new WaitForSeconds(0.1f);
		}
	}
}
