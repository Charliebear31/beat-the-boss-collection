using System.Collections;
using UnityEngine;

public class IceBallWeaponScript : PassThroughWeaponScript
{
	public int growSize = 10;

	public float growthFactor = 0.05f;

	public float growthRate = 0.7f;

	public GameObject iceBall;

	public GameObject iceShard;

	public GameObject iceExplodePrefab;

	public int explodeShardCount = 10;

	public int explodeShardForce = 700;

	public int explodeShardRadius = 10;

	public float minDamageDistance = 1.2f;

	public int[] explodeShardDamage;

	public float[] explodedCoinsPerHit;

	public AudioClip explosionSound;

	public Color colourChange;

	protected bool foundTheFire;

	public GameObject lightning;

	public AudioClip lightningSound;

	protected override void Start()
	{
		base.Start();
		StartCoroutine("GrowIceBall");
	}

	private IEnumerator GrowIceBall()
	{
		Vector3 ballScale = iceBall.gameObject.transform.localScale;
		for (int i = 0; i < growSize; i++)
		{
			ballScale.y += growthFactor;
			ballScale.x += growthFactor;
			iceBall.gameObject.transform.localScale = ballScale;
			yield return new WaitForSeconds(growthRate);
			if ((double)(i / growSize) > 0.5)
			{
				SphereCollider myCollider = base.gameObject.GetComponent<SphereCollider>();
				myCollider.radius = 5f;
			}
		}
		checkDestroy();
	}

	private void checkDestroy()
	{
		for (int i = 0; i < explodeShardCount; i++)
		{
			Vector3 position = base.gameObject.transform.position;
			position.x += Random.value * 30f * 0.1f - 1.5f;
			position.y += Random.value * 30f * 0.1f - 1.5f;
			position.z = -0.43f;
			GameObject gameObject = Object.Instantiate(iceShard) as GameObject;
			if (foundTheFire)
			{
				gameObject.GetComponent<tk2dSprite>().color = colourChange;
			}
			gameObject.transform.position = position;
			Vector3 forward = base.gameObject.transform.position - position;
			Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			gameObject.transform.rotation = rotation;
		}
		GHTool.PlaySound(explosionSound);
		DoExplosion(iceExplodePrefab, explodeShardForce, explosionTorque, explodeShardRadius, 0f, base.gameObject.transform.position);
		BossScript boss = PlayScene.instance.GetBoss();
		boss.AttackBoss(explodeShardDamage[base.weaponLevelInInt], explodedCoinsPerHit[base.weaponLevelInInt], WoundID.Cut, weaponID, boss.head);
		DestroyWeapon();
	}

	public override void OnTriggerEnter(Collider iCollider)
	{
		base.OnTriggerEnter(iCollider);
		if (foundTheFire || !(iCollider.gameObject.GetComponent<FireballWeaponScript>() != null))
		{
			return;
		}
		GameObject gameObject = null;
		if (iCollider.gameObject.transform.parent != null)
		{
			gameObject = iCollider.gameObject.transform.parent.gameObject;
		}
		if (gameObject != null && Vector3.Distance(base.transform.position, gameObject.transform.position) < 0.1f)
		{
			foundTheFire = true;
			StopCoroutine("GrowIceBall");
			growSize *= 2;
			StartCoroutine("GrowIceBall");
			StartCoroutine(ChangeColor());
			StartCoroutine(ShootLightning());
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective64).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective64);
			}
		}
	}

	private IEnumerator ShootLightning()
	{
		PlayScene.instance.whiteLightController.SetAlpha(0.7f, 1f, Color.black);
		Vector3 lightstrike = Vector3.zero;
		lightstrike.z = -3f;
		lightstrike.y = -1f;
		for (int i = 0; i <= growSize / 2; i++)
		{
			lightstrike.x = base.transform.position.x + Random.Range(-1f, 1f);
			if (lightning != null)
			{
				PlayScene.instance.InstantiateManagedGO(lightning, lightstrike, Quaternion.identity);
				GHTool.PlaySound(lightningSound, lightstrike);
			}
			yield return new WaitForSeconds(growthRate * 2f);
		}
		PlayScene.instance.whiteLightController.SetAlpha(0f, 1f, Color.black);
	}

	private IEnumerator ChangeColor()
	{
		int changeIterations = growSize / 2;
		tk2dSprite iceImage = iceBall.GetComponent<tk2dSprite>();
		Color colorDiff = iceImage.color - colourChange;
		colorDiff *= 1f / (float)changeIterations;
		for (int i = 0; i < changeIterations; i++)
		{
			Color oldColour = iceImage.color;
			oldColour -= colorDiff;
			iceImage.color = oldColour;
			yield return new WaitForSeconds(growthRate);
		}
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		PlayScene.instance.whiteLightController.SetAlpha(0f, 1f, Color.black);
	}
}
