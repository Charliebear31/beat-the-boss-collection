using System.Collections;
using UnityEngine;

public class salonChairTopScript : MonoBehaviour
{
	private bool isAnimating;

	public Vector3 topDownOffsetVector = Vector3.one;

	private Vector3 originalPosition = Vector3.zero;

	private bool topIsDown;

	private bool prefabPSAnimating;

	public float timeTopIsDown = 0.4f;

	public float timeForTopToMove = 0.2f;

	private float prefabPSAnimationElapsedTime;

	private bool movingTopUp;

	public GameObject salonChairPSPrefab;

	private GameObject instantiatedPS;

	private BodyPartHead bossHead;

	private float infront_z = -0.54f;

	private float behind_z = -0.48f;

	private GameObject theFrontBit;

	private void Start()
	{
		Transform transform = base.transform.FindChild("salonChairTopFrontLight").FindChild("SalonChairTopFront");
		if (transform != null)
		{
			theFrontBit = transform.gameObject;
		}
		if (theFrontBit != null)
		{
			Vector3 position = theFrontBit.transform.position;
			position.z = behind_z;
			theFrontBit.transform.position = position;
		}
	}

	private void Update()
	{
		if (!isAnimating)
		{
			return;
		}
		if (movingTopUp)
		{
			if (!(base.transform.localPosition == originalPosition))
			{
				return;
			}
			tk2dSprite[] componentsInChildren = GetComponentsInChildren<tk2dSprite>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				if (componentsInChildren[i].spriteId == componentsInChildren[i].GetSpriteIdByName("salonChairTopFrontOn"))
				{
					componentsInChildren[i].color = Color.clear;
				}
			}
			if (instantiatedPS != null)
			{
				instantiatedPS.GetComponentInChildren<ParticleEmitter>().particleEmitter.emit = false;
			}
			isAnimating = false;
			topIsDown = false;
			prefabPSAnimating = false;
			movingTopUp = false;
			MonoBehaviour.print("top animation finished");
		}
		else if (prefabPSAnimating)
		{
			prefabPSAnimationElapsedTime += Time.deltaTime;
			if (!(prefabPSAnimationElapsedTime > timeTopIsDown))
			{
				return;
			}
			if (bossHead != null)
			{
				bossHead.SetHairStyle(HairStyle.Afro);
				new MessageAddCash(-20f);
				if (bossHead.crazyHairGO != null)
				{
					GameController.instance.ghTool.FadeTo(bossHead.crazyHairGO, 1f, timeForTopToMove / 2f);
				}
			}
			movingTopUp = true;
			GHUtility.MoveTo(base.gameObject, originalPosition, timeForTopToMove);
		}
		else if (!prefabPSAnimating && topIsDown)
		{
			if (salonChairPSPrefab != null)
			{
				if (instantiatedPS == null)
				{
					instantiatedPS = Object.Instantiate(salonChairPSPrefab, base.transform.position, Quaternion.identity) as GameObject;
				}
				else
				{
					instantiatedPS.GetComponentInChildren<ParticleEmitter>().particleEmitter.emit = true;
				}
			}
			prefabPSAnimating = true;
			prefabPSAnimationElapsedTime = 0f;
		}
		else
		{
			if (topIsDown)
			{
				return;
			}
			tk2dSprite[] componentsInChildren2 = GetComponentsInChildren<tk2dSprite>();
			for (int j = 0; j < componentsInChildren2.Length; j++)
			{
				if (componentsInChildren2[j].spriteId == componentsInChildren2[j].GetSpriteIdByName("salonChairTopFrontOn"))
				{
					componentsInChildren2[j].color = Color.white;
				}
			}
			if (base.transform.localPosition == originalPosition + topDownOffsetVector)
			{
				topIsDown = true;
			}
		}
	}

	public bool isTopAnimating()
	{
		return isAnimating;
	}

	public void startAnimation(BodyPart bossHead)
	{
		this.bossHead = bossHead as BodyPartHead;
		if (GameController.instance.Coins >= 20f)
		{
			if (this.bossHead != null && this.bossHead.crazyHairGO != null)
			{
				StartCoroutine(WaitAndFadeHair(this.bossHead.crazyHairGO));
			}
			isAnimating = true;
			originalPosition = base.transform.localPosition;
			GHUtility.MoveTo(base.gameObject, base.transform.localPosition + topDownOffsetVector, timeForTopToMove);
		}
		else
		{
			new MessageMakeBossTalk(BossText.NeedMoreCash, BossSound.None, BossExpression.Laugh);
			GHUtility.PlaySound(Sound.soundFail);
		}
	}

	public void setTopPartZ(bool infront)
	{
		if (theFrontBit != null)
		{
			Vector3 position = theFrontBit.transform.position;
			position.z = ((!infront) ? behind_z : infront_z);
			theFrontBit.transform.position = position;
		}
	}

	protected IEnumerator WaitAndFadeHair(GameObject iCrazyHairGO)
	{
		yield return new WaitForSeconds(1f);
		GameController.instance.ghTool.FadeTo(iCrazyHairGO, 0f, timeForTopToMove * 3f);
	}
}
