using System.Collections;
using UnityEngine;

public class ChocolateBoxScript : GrenadeWeaponScript
{
	public GameObject chocolatePrefab;

	public float detonateTimer = 4f;

	public int numOfChocolatePerExposion = 8;

	private float PulsateTime = 0.2f;

	private float TimeBetweenPulse = 0.2f;

	private Color PulsateToColor = new Color(0.7f, 0.7f, 0.7f, 1f);

	private bool triggered;

	protected override void Start()
	{
		base.Start();
		base.transform.parent = PlayScene.instance.GetCurrentStage().transform;
		base.gameObject.GetComponent<tk2dSprite>().spriteId = base.gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName("ChocolateBox0" + Random.Range(1, 3));
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (!triggered)
		{
			triggered = true;
			StartCoroutine(StartPulsating());
			StartCoroutine(Detonate());
		}
	}

	protected IEnumerator Detonate()
	{
		yield return new WaitForSeconds(detonateTimer);
		if (explosionPrefab != null)
		{
			PlayScene.instance.InstantiateManagedGO(explosionPrefab[base.weaponLevelInInt], base.transform.position, Quaternion.identity);
		}
		if (chocolatePrefab != null)
		{
			GameObject[] chocolateGO = new GameObject[numOfChocolatePerExposion];
			for (int j = 0; j < numOfChocolatePerExposion; j++)
			{
				chocolateGO[j] = PlayScene.instance.InstantiateManagedGO(chocolatePrefab, base.transform.position, Quaternion.identity);
				if (chocolateGO[j] != null && chocolateGO[j].rigidbody != null && chocolateGO[j].collider != null)
				{
					chocolateGO[j].GetComponent<WeaponScript>().InitWeaponScript(base.transform.position, base.weaponLevelInInt);
					chocolateGO[j].collider.enabled = false;
					chocolateGO[j].rigidbody.AddForce(Random.Range(-100f, 100f), Random.Range(200f, 250f), 0f, ForceMode.Acceleration);
				}
			}
			yield return new WaitForSeconds(0.1f);
			for (int i = 0; i < numOfChocolatePerExposion; i++)
			{
				if (chocolateGO[i] != null && chocolateGO[i].collider != null)
				{
					chocolateGO[i].collider.enabled = true;
				}
			}
		}
		DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.transform.position);
		Object.Destroy(base.gameObject);
	}

	protected IEnumerator StartPulsating()
	{
		float goodWaitTime = Time.deltaTime;
		int changeIterations = (int)(PulsateTime / goodWaitTime);
		tk2dSprite boxSprite = base.gameObject.GetComponent<tk2dSprite>();
		Color colourDifference = boxSprite.color - PulsateToColor;
		colourDifference *= 1f / (float)changeIterations;
		while (true)
		{
			for (int j = 0; j < changeIterations; j++)
			{
				Color oldColour2 = boxSprite.color;
				oldColour2.r -= colourDifference.r;
				oldColour2.g -= colourDifference.g;
				oldColour2.b -= colourDifference.b;
				boxSprite.color = oldColour2;
				yield return new WaitForSeconds(goodWaitTime);
			}
			for (int i = 0; i < changeIterations; i++)
			{
				Color oldColour = boxSprite.color;
				oldColour.r += colourDifference.r;
				oldColour.g += colourDifference.g;
				oldColour.b += colourDifference.b;
				boxSprite.color = oldColour;
				yield return new WaitForSeconds(goodWaitTime);
			}
			yield return new WaitForSeconds(TimeBetweenPulse);
		}
	}
}
