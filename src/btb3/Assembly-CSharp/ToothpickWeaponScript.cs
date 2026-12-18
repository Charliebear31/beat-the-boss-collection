using System.Collections;
using UnityEngine;

public class ToothpickWeaponScript : ArrowWeaponScript
{
	public string flagImage = "ToothpickFlag";

	public string[] fruitImage = new string[2] { "ToothpickFruitFull", "ToothpickFruitHalf" };

	public string[] umbrellaImage = new string[3] { "ToothpickUmbrellaGreen", "ToothpickUmbrellaViolet", "ToothpickUmbrellaRed" };

	public string flossImage = string.Empty;

	public float[] normalWeight = new float[2] { 1f, 1f };

	public float[] flagWeight = new float[2] { 0f, 0.3f };

	public float[] fruitWeight = new float[2] { 0.5f, 0.8f };

	public float[] umbrellaWeight = new float[2] { 0f, 0.4f };

	public float[] flossWeight = new float[2];

	protected float UmbrellaSpinCD = 0.2f;

	private int umbrellaIndex = -1;

	private bool spin;

	public override void InitWeaponScript(Vector3 iWeaponPosition, int iWeaponLevel)
	{
		base.InitWeaponScript(iWeaponPosition, iWeaponLevel);
		tk2dSprite component = GetComponent<tk2dSprite>();
		float num = Random.Range(0f, normalWeight[base.weaponLevelInInt] + flagWeight[base.weaponLevelInInt] + fruitWeight[base.weaponLevelInInt] + umbrellaWeight[base.weaponLevelInInt] + flossWeight[base.weaponLevelInInt]);
		if (!((num -= normalWeight[base.weaponLevelInInt]) <= 0f))
		{
			if ((num -= flagWeight[base.weaponLevelInInt]) <= 0f)
			{
				component.SetSprite(flagImage);
			}
			else if ((num -= fruitWeight[base.weaponLevelInInt]) <= 0f)
			{
				component.SetSprite(fruitImage[Random.Range(0, fruitImage.Length)]);
			}
			else if ((num -= umbrellaWeight[base.weaponLevelInInt]) <= 0f)
			{
				umbrellaIndex = Random.Range(0, umbrellaImage.Length);
				spin = true;
				StartCoroutine(SpinUmbrella(component));
				Invoke("reduceVelocity", 0.05f);
			}
			else if ((num -= flossWeight[base.weaponLevelInInt]) <= 0f)
			{
				component.SetSprite(flossImage);
			}
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		spin = false;
		base.OnCollisionEnter(iCollision);
		if (hasStabbedBoss && umbrellaIndex >= 0)
		{
			tk2dSprite component = GetComponent<tk2dSprite>();
			component.SetSprite(umbrellaImage[umbrellaIndex] + "Open");
		}
	}

	private void setRandomColor(GameObject obj, float opacity = 1f)
	{
		int num = Random.Range(0, 3);
		Color color = Color.clear;
		switch (num)
		{
		case 0:
			color = Color.yellow;
			break;
		case 1:
			color = Color.magenta;
			break;
		case 2:
			color = Color.cyan;
			break;
		}
		color *= opacity;
		tk2dSprite component = obj.GetComponent<tk2dSprite>();
		component.color = color;
	}

	private void reduceVelocity()
	{
		if (base.gameObject.GetComponent<Rigidbody>() != null)
		{
			base.gameObject.GetComponent<Rigidbody>().velocity *= 0.4f;
		}
	}

	private IEnumerator SpinUmbrella(tk2dSprite sprite)
	{
		int j = 1;
		while (spin)
		{
			sprite.SetSprite(umbrellaImage[umbrellaIndex] + (j + 1));
			j++;
			j %= 3;
			yield return new WaitForSeconds(UmbrellaSpinCD);
		}
	}
}
