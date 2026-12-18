using System.Collections;
using UnityEngine;

public class FlyingBirdCustomizationIconScript : WeaponCustomizationIconScript
{
	public GameObject birdBody;

	public GameObject birdNeck;

	public GameObject birdHead;

	public GameObject customBirdHead;

	public string moveSprite;

	public string holdSprite;

	public float headRadius = 0.07f;

	public float bodyLength = 13f / 32f;

	public float neckLength = 0.08749998f;

	public float moveTime = 1f;

	public float stayTime = 0.5f;

	public Vector3 moveAmount = Vector3.zero;

	protected tk2dSprite birdHeadSprite;

	protected tk2dSprite customBirdHeadSprite;

	protected SkinID currentSkin;

	protected Vector3 neckLocalPosition = Vector3.zero;

	protected override void Start()
	{
		base.Start();
		currentSkin = GameModel.instance.weaponModel.GetWeaponInfo(weaponID).skinID;
		if (birdNeck != null)
		{
			neckLocalPosition = birdNeck.transform.localPosition;
		}
		if (birdHead != null)
		{
			birdHeadSprite = birdHead.GetComponent<tk2dSprite>();
		}
		if (customBirdHead != null)
		{
			customBirdHeadSprite = customBirdHead.GetComponent<tk2dSprite>();
		}
		StartCoroutine(MoveBird());
	}

	public override void SwitchSkin(SkinID iSkinID)
	{
		base.SwitchSkin(iSkinID);
		currentSkin = iSkinID;
	}

	public virtual IEnumerator MoveBird()
	{
		GHTool.MoveBy(birdBody, moveAmount, moveTime);
		if (birdHeadSprite != null && customBirdHeadSprite != null)
		{
			int spriteIdByName = birdHeadSprite.GetSpriteIdByName(moveSprite);
			birdHeadSprite.spriteId = spriteIdByName;
			spriteIdByName = customBirdHeadSprite.GetSpriteIdByName(moveSprite + "_gradient");
			customBirdHeadSprite.spriteId = spriteIdByName;
			SwitchSkin(currentSkin);
		}
		yield return new WaitForSeconds(moveTime);
		StartCoroutine(HoldBird());
	}

	public virtual IEnumerator HoldBird()
	{
		GHTool.MoveBy(birdBody, -moveAmount, 0f);
		if (birdHeadSprite != null && customBirdHeadSprite != null)
		{
			int spriteIdByName = birdHeadSprite.GetSpriteIdByName(holdSprite);
			birdHeadSprite.spriteId = spriteIdByName;
			spriteIdByName = customBirdHeadSprite.GetSpriteIdByName(holdSprite + "_gradient");
			customBirdHeadSprite.spriteId = spriteIdByName;
			SwitchSkin(currentSkin);
		}
		yield return new WaitForSeconds(stayTime);
		StartCoroutine(MoveBird());
	}

	protected virtual void Update()
	{
		StretchBird(birdHead.transform.position, birdBody.transform.position);
	}

	protected virtual void StretchBird(Vector3 iBeganPos, Vector3 iEndedPos)
	{
		Vector3 vector = iEndedPos - iBeganPos;
		if (vector.magnitude > headRadius + bodyLength / 2f)
		{
			birdNeck.transform.position = (iEndedPos + iBeganPos) / 2f;
			Vector3 localPosition = birdNeck.transform.localPosition;
			localPosition.x = neckLocalPosition.x;
			localPosition.z = neckLocalPosition.z;
			birdNeck.transform.localPosition = localPosition;
			birdNeck.transform.localScale = new Vector3(1f, vector.magnitude / neckLength, 1f);
		}
	}
}
