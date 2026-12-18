using System.Collections;
using UnityEngine;

public class BowlingBallWeaponScript : MeleeWeaponScript
{
	private bool canHitPin = true;

	private bool hasBeenDragged;

	private GameObject[] allPins = new GameObject[10];

	private int currentPinIndex;

	private float MOVE_DOWN = 0.5f;

	private Vector3 pin1Position = new Vector3(-2.294315f, -0.6527117f, -0.48f);

	private Vector3 pin2Position = new Vector3(-2.441411f, -1.619264f, -0.48f);

	private Vector3 pin3Position = new Vector3(-2.174573f, -1.619264f, -0.48f);

	private float fadePinTime = 0.5f;

	protected override void Update()
	{
		base.Update();
		if (dragger.isBeingDragged)
		{
			hasBeenDragged = true;
		}
	}

	public void AddPin(GameObject iPin)
	{
		if (allPins[currentPinIndex] != null)
		{
			Object.Destroy(allPins[currentPinIndex]);
		}
		allPins[currentPinIndex] = iPin;
		currentPinIndex++;
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if ((explosionCount < maximumExplosionTimes || maximumExplosionTimes == -1) && explosionCoolDownTimer <= 0f && (dragger.isBeingDragged || !onlyExplodeOnDragged))
		{
			float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
			if (sqrMagnitude >= velocityToExplode && collision.gameObject.tag == "BodyPart")
			{
				if (dragger.isBeingDragged)
				{
					SendBossDamage(collision);
				}
				else
				{
					BodyPart component = collision.gameObject.GetComponent<BodyPart>();
					new MessageAttackBoss(component, damage[currentLevel], weaponType, woundType, coinsPerHit[currentLevel] * 0.4f, criticalMultiplier);
				}
				GHUtility.PlaySound(collideBossSounds, base.transform.position);
				DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
				explosionCoolDownTimer = explosionCoolDown;
				explosionCount++;
			}
		}
		if (canHitPin && collision.gameObject.name == "BowlingPin" && hasBeenDragged)
		{
			float sqrMagnitude2 = collision.relativeVelocity.sqrMagnitude;
			if (sqrMagnitude2 > 15f)
			{
				canHitPin = false;
				new MessageCreateCoins(coinsPerHit[currentLevel] * 3f, base.transform);
				GHUtility.PlaySound(Sound.soundBowlingStrike);
				StartCoroutine(RemoveAllPinsSoon());
			}
		}
	}

	public IEnumerator PlaceNewPins(float iWaitTime)
	{
		yield return new WaitForSeconds(iWaitTime);
		bool pinsOnLeft = false;
		if (base.transform.position.x > 0f)
		{
			pinsOnLeft = true;
		}
		Vector3 pinPosition = Vector3.zero;
		if (allPins[0] != null)
		{
			for (int i = 0; i < 3; i++)
			{
				if (allPins[i] != null)
				{
					GameController.instance.ghTool.FadeTo(allPins[i], 1f, fadePinTime);
					switch (i)
					{
					case 0:
						pinPosition = pin1Position;
						break;
					case 1:
						pinPosition = pin2Position;
						break;
					case 2:
						pinPosition = pin3Position;
						break;
					}
					if (!pinsOnLeft)
					{
						pinPosition.x *= -1f;
					}
					pinPosition.y -= MOVE_DOWN;
					allPins[i].transform.rotation = Quaternion.identity;
					allPins[i].transform.position = pinPosition;
					allPins[i].rigidbody.isKinematic = true;
					allPins[i].collider.enabled = false;
					StartCoroutine(EnablePinSoon(allPins[i]));
				}
			}
		}
		canHitPin = true;
	}

	private IEnumerator EnablePinSoon(GameObject iPin)
	{
		yield return new WaitForSeconds(0.001f);
		iPin.rigidbody.isKinematic = false;
		iPin.rigidbody.AddForce(0f, 0.0001f, 0f);
		iPin.collider.enabled = true;
	}

	private IEnumerator RemoveAllPinsSoon()
	{
		yield return new WaitForSeconds(1f);
		StartCoroutine(PlaceNewPins(2f));
		for (int i = 0; i < allPins.Length && allPins[i] != null; i++)
		{
			StartCoroutine(DestroyPin(allPins[i]));
			yield return new WaitForSeconds(0.3f);
		}
	}

	private IEnumerator DestroyPin(GameObject iPin)
	{
		GameController.instance.ghTool.FadeTo(iPin, 0f, fadePinTime);
		yield return new WaitForSeconds(fadePinTime + 0.001f);
		iPin.transform.position = new Vector3(1000f, 1000f, 1000f);
		iPin.rigidbody.isKinematic = true;
		iPin.collider.enabled = false;
	}
}
