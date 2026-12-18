using System.Collections;
using UnityEngine;

public class CrazyFishCustomizationIconScript : WeaponCustomizationIconScript
{
	private tk2dSprite[] sprites;

	private SkinID currentSkin;

	protected override void Start()
	{
		base.Start();
		sprites = GetComponentsInChildren<tk2dSprite>();
		StartCoroutine(Bite());
	}

	private IEnumerator Bite()
	{
		while (true)
		{
			for (int i = 0; i < 3; i++)
			{
				SwitchSprite("ZombieHeadOpen");
				yield return new WaitForSeconds(0.2f);
				SwitchSprite("ZombieHeadClosed");
				yield return new WaitForSeconds(0.2f);
			}
			yield return new WaitForSeconds(0.5f);
			SwitchSprite("ZombieHeadOpen");
			yield return new WaitForSeconds(0.5f);
		}
	}

	private void SwitchSprite(string name)
	{
		sprites[0].SetSprite(name);
		sprites[1].SetSprite(name + "_gradient");
		WeaponCustomizationSprite[] array = weaponCustomizationSprites;
		foreach (WeaponCustomizationSprite weaponCustomizationSprite in array)
		{
			weaponCustomizationSprite.SetSkin(currentSkin);
		}
	}

	public override void SwitchSkin(SkinID iSkinID)
	{
		base.SwitchSkin(iSkinID);
		currentSkin = iSkinID;
	}
}
