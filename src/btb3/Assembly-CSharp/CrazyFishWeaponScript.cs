using System.Collections;
using UnityEngine;

public class CrazyFishWeaponScript : SpikyGloveWeaponScript
{
	public float[] InitialBiteWait = new float[2] { 1f, 0.5f };

	public float[] BetweenBiteWait = new float[2] { 0.5f, 0.3f };

	private int TimeToBite = 3;

	public float FallOffLaunchForce = 175f;

	private bool hasBit;

	private BodyPart attachedBodyPart;

	public string OpenMouthImage = "CrazyFish";

	public string ClosedMouthImage = "CrazyFishClosed";

	private tk2dSprite[] sprites;

	protected override void FixedUpdate()
	{
		if (!hasBit)
		{
			base.FixedUpdate();
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			hasBit = true;
			Object.Destroy(base.gameObject.GetComponent<Rigidbody>());
			base.gameObject.GetComponent<Collider>().enabled = false;
			BossScript boss = PlayScene.instance.GetBoss();
			if (boss != null)
			{
				boss.AttachToBoss(base.gameObject, iCollision.gameObject);
			}
			SoundManager.instance.PlaySound(collideBossSounds, theTransform.position);
			attachedBodyPart = iCollision.gameObject.GetComponent<BodyPart>();
			SendBossDamage(attachedBodyPart);
			DoExplosion(GetExplosionPrefabOnBoss(), explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			StartCoroutine(BiteBoss());
		}
	}

	private IEnumerator BiteBoss()
	{
		sprites = base.gameObject.GetComponentsInChildren<tk2dSprite>();
		SwitchSprite(ClosedMouthImage);
		yield return new WaitForSeconds(InitialBiteWait[base.weaponLevelInInt] / 2f);
		SwitchSprite(OpenMouthImage);
		yield return new WaitForSeconds(InitialBiteWait[base.weaponLevelInInt] / 2f);
		for (int i = 0; i < TimeToBite; i++)
		{
			SwitchSprite(ClosedMouthImage);
			SoundManager.instance.PlaySound(collideBossSounds, theTransform.position);
			SendBossDamage(attachedBodyPart);
			DoExplosion(GetExplosionPrefabOnBoss(), explosionForce / 2f, explosionTorque / 2f, explosionRadius, explosionUpwardMult, theTransform.position);
			yield return new WaitForSeconds(BetweenBiteWait[base.weaponLevelInInt] / 2f);
			if (i < TimeToBite - 1)
			{
				SwitchSprite(OpenMouthImage);
				yield return new WaitForSeconds(BetweenBiteWait[base.weaponLevelInInt] / 2f);
			}
		}
		yield return new WaitForSeconds(InitialBiteWait[base.weaponLevelInInt]);
		Rigidbody fish = base.gameObject.AddComponent<Rigidbody>();
		if (fish == null)
		{
			fish = base.gameObject.GetComponent<Rigidbody>();
		}
		fish.constraints = (RigidbodyConstraints)56;
		Vector3 RandomForce = Quaternion.Euler(0f, 0f, Random.Range(30f, 150f)) * Vector3.right * FallOffLaunchForce;
		fish.AddForce(RandomForce, ForceMode.Acceleration);
		fish.AddTorque(0f, 0f, (!(RandomForce.x > 0f)) ? 400f : (-400f), ForceMode.Acceleration);
	}

	private void SwitchSprite(string name)
	{
		sprites[0].SetSprite(name);
		if (isCustomizable)
		{
			sprites[1].SetSprite(name + "_gradient");
			weaponCustomizationSprites[0].SetSkin(currentSkin);
		}
	}
}
