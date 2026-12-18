using System.Collections;
using UnityEngine;

public class FeatherWeaponScript : SlashWeaponScript
{
	public Color[] randomColours;

	public bool rotate = true;

	public float rotateDegrees = 30f;

	public float rotateTime = 0.5f;

	public float chanceOfBarf = 0.04f;

	public int minLevelToBarf = 1;

	protected override void Start()
	{
		base.Start();
		GHUtility.RotateBy(base.gameObject, Vector3.forward * (0f - rotateDegrees / 2f), 0f);
		StartCoroutine(rotateHelper(rotateDegrees, rotateTime));
		GetComponent<tk2dSprite>().color = pickRandomColour();
	}

	public override void WeaponAction(Vector3 iTouchEndedPosition, TouchType iTouchType)
	{
		if (iTouchType == TouchType.OnBegan)
		{
			GetComponent<tk2dSprite>().color = pickRandomColour();
		}
		base.WeaponAction(iTouchEndedPosition, iTouchType);
	}

	protected override void OnTriggerEnter(Collider icollider)
	{
		if (currentLevel >= minLevelToBarf && explosionCoolDownTimer <= 0f && Random.value < chanceOfBarf * (float)currentLevel)
		{
			explosionCoolDownTimer = explosionCoolDown;
			if (icollider.tag == "BodyPart")
			{
				GameController.instance.currentBossRef.MakeBossPuke();
				new MessageCreateCoins(Random.Range(6, 12));
			}
		}
		else
		{
			base.OnTriggerEnter(icollider);
		}
	}

	private Color pickRandomColour()
	{
		if (randomColours != null && randomColours.Length > 0)
		{
			int num = randomColours.Length;
			int max = num - (2 - currentLevel) * num / 3;
			return randomColours[Random.Range(0, max)];
		}
		return Color.white;
	}

	private IEnumerator rotateHelper(float degrees, float time)
	{
		Vector3 degreesVector = Vector3.zero;
		degreesVector.z = degrees;
		while (rotate)
		{
			GHUtility.RotateBy(base.gameObject, degreesVector, time);
			yield return new WaitForSeconds(time);
			degreesVector.z *= -1f;
			GHUtility.RotateBy(base.gameObject, degreesVector, time);
			yield return new WaitForSeconds(time);
			degreesVector.z *= -1f;
		}
	}
}
