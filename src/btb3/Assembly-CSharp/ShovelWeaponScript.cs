using System.Collections;
using UnityEngine;

public class ShovelWeaponScript : HandAxeWeaponScript
{
	public tk2dSprite bloodSprite;

	protected int numberOfCactushit;

	private int ShovelBloodLevel;

	protected override void OnCollisionEnter(Collision collision)
	{
		CactusWeaponScript component = collision.gameObject.GetComponent<CactusWeaponScript>();
		if (component != null && base.gameObject.GetComponent<Rigidbody>().velocity.sqrMagnitude >= hitBossVelocitySquare)
		{
			numberOfCactushit++;
			if (collideBossSounds != null)
			{
				SoundManager.instance.PlaySound(collideBossSounds, base.transform.position);
			}
			component.DestroyWeapon();
			if (numberOfCactushit == 3)
			{
				ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia30, 1);
				numberOfCactushit = 0;
				Debug.Log("Objective Wack Cactus Complete");
			}
		}
		if (hasCollidedBoss || !(base.gameObject.GetComponent<Rigidbody>().velocity.sqrMagnitude >= hitBossVelocitySquare))
		{
			return;
		}
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (!(sqrMagnitude >= hitBossVelocitySquare) || !(collision.gameObject.tag == "BodyPart"))
		{
			return;
		}
		hasCollidedBoss = true;
		StopCoroutine("RunHitCoolDownTimer");
		StartCoroutine("RunHitCoolDownTimer");
		if (PlayScene.instance.GetBoss().IsBossDead() || Random.value < 0.2f)
		{
		}
		bool flag = true;
		Vector3 zero = Vector3.zero;
		ContactPoint[] contacts = collision.contacts;
		for (int i = 0; i < contacts.Length; i++)
		{
			ContactPoint contactPoint = contacts[i];
			if (contactPoint.thisCollider.name == "NoCut")
			{
				flag = false;
			}
			else
			{
				zero = contactPoint.point;
			}
		}
		if (flag)
		{
			SendBossMeleeDamage(collision, dragScript.isBeingDragged);
			if (collideBossSounds != null)
			{
				SoundManager.instance.PlaySound(collideBossSounds, base.transform.position);
			}
			DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, collision.transform.position);
			hitCount++;
			int num = (int)(Random.value * 100f);
			if (hitCount == 3)
			{
				AddBlood();
				hitCount = 0;
			}
			else if (hitCount == 2 && num < 30)
			{
				AddBlood();
			}
			else if (hitCount == 1 && num < 10)
			{
				AddBlood();
			}
		}
	}

	protected new void AddBlood()
	{
		Debug.Log("ShovelBloodLevel = " + ShovelBloodLevel);
		if (ShovelBloodLevel == 0)
		{
			Color color = bloodSprite.color;
			color.a = 0.3f;
			bloodSprite.color = color;
			ShovelBloodLevel++;
		}
		else if (ShovelBloodLevel == 1)
		{
			Color color2 = bloodSprite.color;
			color2.a = 0.6f;
			bloodSprite.color = color2;
			ShovelBloodLevel++;
		}
		else if (ShovelBloodLevel >= 2)
		{
			Color color3 = bloodSprite.color;
			color3.a = 1f;
			bloodSprite.color = color3;
			StartCoroutine(RemoveBlood());
		}
	}

	private IEnumerator RemoveBlood()
	{
		Debug.Log("RemoveBlood");
		yield return new WaitForSeconds(5f);
		GHTool.FadeTo(bloodSprite.gameObject, 0f, 5f);
		ShovelBloodLevel = 0;
	}
}
