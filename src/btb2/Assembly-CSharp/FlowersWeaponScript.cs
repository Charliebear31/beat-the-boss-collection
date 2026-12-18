using System.Collections;
using UnityEngine;

public class FlowersWeaponScript : SwordActionMeleeWeaponScript
{
	public GameObject flowerPetalPrefab;

	public ParticleSystem[] flowerPetalPS;

	private float petalCooldownTime = 1f;

	private bool canSpawnPetals = true;

	private int[] spawnNumOfPetals = new int[2] { 1, 3 };

	private float levelOnePSRation = 0.2f;

	protected override void Start()
	{
		base.Start();
		if (flowerPetalPS.Length > 0 && base.weaponLevelInInt <= 0)
		{
			ParticleSystem[] array = flowerPetalPS;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].emissionRate *= levelOnePSRation;
			}
		}
	}

	protected override void OnDragMoved()
	{
		base.OnDragMoved();
		if (!(base.rigidbody.velocity.sqrMagnitude > 1f) || !canSpawnPetals || !(flowerPetalPrefab != null))
		{
			return;
		}
		for (int i = 0; i < Random.Range(0, spawnNumOfPetals[base.weaponLevelInInt] + 1); i++)
		{
			GameObject gameObject = PlayScene.instance.InstantiateManagedGO(flowerPetalPrefab, base.transform.position, Quaternion.identity);
			if (gameObject != null)
			{
				gameObject.GetComponent<tk2dSprite>().spriteId = gameObject.GetComponent<tk2dSprite>().GetSpriteIdByName("FlowerPetal0" + Random.Range(1, 8));
				gameObject.GetComponent<WeaponScript>().InitWeaponScript(base.transform.position, base.weaponLevelInInt);
			}
		}
		canSpawnPetals = false;
		StartCoroutine(runCooldown());
	}

	protected IEnumerator runCooldown()
	{
		yield return new WaitForSeconds(petalCooldownTime * Random.Range(0.8f, 1.2f));
		canSpawnPetals = true;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		float sqrMagnitude = base.gameObject.rigidbody.velocity.sqrMagnitude;
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART && sqrMagnitude < 5f)
		{
			float value = Random.value;
			if (value < 0.1f)
			{
				PlayScene.instance.GetCurrentBoss().PlayDazzledAction();
			}
			else if (value < 0.2f)
			{
				PlayScene.instance.GetCurrentBoss().PlayLaughShort0Action();
			}
		}
	}
}
