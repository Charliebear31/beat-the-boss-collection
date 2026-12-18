using System.Collections;
using UnityEngine;

public class CrabCustomizationIconScript : WeaponCustomizationIconScript
{
	public GameObject crab1;

	public GameObject crab2;

	public GameObject crab1Custom;

	public GameObject crab2Custom;

	private SkinID currentSkin;

	private tk2dSprite crab1Sprite;

	private tk2dSprite crab2Sprite;

	private tk2dSprite crab1CustomSprite;

	private tk2dSprite crab2CustomSprite;

	public string crab1SpriteName;

	public string crab2SpriteName;

	public float animationRate = 0.5f;

	public int maxFrame = 2;

	public int minFrame = 1;

	protected int crab1Frame = 1;

	protected int crab2Frame = 1;

	protected override void Start()
	{
		base.Start();
		currentSkin = GameModel.instance.weaponModel.GetWeaponInfo(weaponID).skinID;
		crab1Frame = minFrame;
		crab2Frame = minFrame;
		crab1Sprite = crab1.GetComponent<tk2dSprite>();
		if (crab1Custom != null)
		{
			crab1CustomSprite = crab1Custom.GetComponent<tk2dSprite>();
		}
		crab2Sprite = crab2.GetComponent<tk2dSprite>();
		if (crab2Custom != null)
		{
			crab2CustomSprite = crab2Custom.GetComponent<tk2dSprite>();
		}
		StartCoroutine(SwitchCrab1(animationRate));
		StartCoroutine(SwitchCrab2(animationRate / 2f));
	}

	public override void SwitchSkin(SkinID iSkinID)
	{
		base.SwitchSkin(iSkinID);
		currentSkin = iSkinID;
	}

	public virtual IEnumerator SwitchCrab1(float rate)
	{
		yield return new WaitForSeconds(rate);
		string newSpriteName2 = string.Empty;
		if (crab1Frame > maxFrame)
		{
			crab1Frame = minFrame;
		}
		newSpriteName2 = crab1SpriteName + crab1Frame;
		if (crab1Sprite != null && crab1CustomSprite != null)
		{
			int spriteIdByName = crab1Sprite.GetSpriteIdByName(newSpriteName2);
			crab1Sprite.spriteId = spriteIdByName;
			spriteIdByName = crab1CustomSprite.GetSpriteIdByName(newSpriteName2 + "_gradient");
			crab1CustomSprite.spriteId = spriteIdByName;
			SwitchSkin(currentSkin);
		}
		crab1Frame++;
		StartCoroutine(SwitchCrab1(animationRate));
	}

	public virtual IEnumerator SwitchCrab2(float rate)
	{
		yield return new WaitForSeconds(rate);
		string newSpriteName2 = string.Empty;
		if (crab2Frame > maxFrame)
		{
			crab2Frame = minFrame;
		}
		newSpriteName2 = crab2SpriteName + crab2Frame;
		if (crab2Sprite != null && crab2CustomSprite != null)
		{
			int spriteIdByName = crab2Sprite.GetSpriteIdByName(newSpriteName2);
			crab2Sprite.spriteId = spriteIdByName;
			spriteIdByName = crab2CustomSprite.GetSpriteIdByName(newSpriteName2 + "_gradient");
			crab2CustomSprite.spriteId = spriteIdByName;
			SwitchSkin(currentSkin);
		}
		crab2Frame++;
		StartCoroutine(SwitchCrab2(animationRate));
	}
}
