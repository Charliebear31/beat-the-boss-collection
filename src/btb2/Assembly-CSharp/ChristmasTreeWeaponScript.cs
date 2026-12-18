using System.Collections;
using UnityEngine;

public class ChristmasTreeWeaponScript : WeaponScript
{
	public float bossHitCoolDownTime = 1f;

	public string treeName2 = string.Empty;

	public string treeName3 = string.Empty;

	public GameObject ornaments;

	public float burnHitCoolDownTime = 0.2f;

	public float[] burningDamage = new float[2] { 1f, 1f };

	public float[] burningCoinsPerHit = new float[2] { 1f, 1.5f };

	public AudioClip[] burnHitSound;

	public float destroyPSTime = 0.4f;

	public GameObject destroyTreePSPrefab;

	public AudioClip destroyTreeSound;

	public float tree1Height = 0.37f;

	public float tree2Height = 0.54f;

	public float tree3Height = 1.35f;

	public float shakeIntensity = 0.001f;

	public float shakeDecay = 0.001f;

	public float moveTime = 1f;

	public float holdTime = 0.05f;

	public AudioClip[] moveTreeSound;

	protected float floorY = -1f;

	public float treeAnimationOffset = 0.1f;

	public float treeAnimationOffsetTime = 0.05f;

	protected override void Start()
	{
		base.Start();
		floorY = 0f - PlayScene.instance.mainCamera.orthographicSize;
		float num = destroyTime - destroyPSTime;
		StartCoroutine("SwitchImage1", holdTime / 2f);
		StartCoroutine("MoveTree", holdTime);
		StartCoroutine("BurnTree", num);
		PlayScene.instance.mainCameraScript.shakeCamera(shakeIntensity, shakeDecay);
		Vector3 position = theTransform.position;
		position.y = (0f - tree1Height) / 2f + floorY;
		Vector3 position2 = theTransform.position;
		position2.y = tree1Height / 2f + floorY;
		GHTool.Move(base.gameObject, position, position2, holdTime / 2f);
		base.gameObject.transform.position = position2;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (hasCollided)
		{
			return;
		}
		GameObject gameObject = null;
		if (!(iCollision.gameObject.tag == GHConst.TAG_BODY_PART))
		{
			return;
		}
		hasCollided = true;
		gameObject = GetExplosionPrefabOnBoss();
		GHTool.PlaySound(collideBossSounds, iCollision.transform.position);
		if (weaponID == WeaponID.BB && Random.value > 0.8f)
		{
			SendBossDamage(iCollision, iCanSetExpression: false);
			if (!PlayScene.instance.GetBoss().IsBossDead())
			{
				PlayScene.instance.GetBoss().SetBossExpressionWithSound(BossExpression.Laugh, BossSound.ShortLaugh1);
			}
		}
		else
		{
			SendBossDamage(iCollision);
		}
		DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollision.transform.position);
		StartCoroutine("TreeHitCoolDown");
	}

	protected virtual IEnumerator TreeHitCoolDown()
	{
		yield return new WaitForSeconds(bossHitCoolDownTime);
		hasCollided = false;
	}

	protected virtual IEnumerator SwitchImage1(float waitTime)
	{
		yield return new WaitForSeconds(waitTime);
		GHTool.SwitchImageTo(base.gameObject, treeName2);
		Vector3 oldPosition = theTransform.position;
		oldPosition.y = tree1Height - tree2Height / 2f + floorY;
		Vector3 newPosition = theTransform.position;
		newPosition.y = tree2Height / 2f + floorY;
		GHTool.Move(base.gameObject, oldPosition, newPosition, holdTime / 2f);
	}

	protected virtual IEnumerator MoveTree(float waitTime)
	{
		yield return new WaitForSeconds(waitTime);
		GHTool.SwitchImageTo(base.gameObject, treeName3);
		if (base.weaponLevelInInt == 1 && Random.value > 0.5f)
		{
			ornaments.SetActive(value: true);
		}
		Vector3 newPosition = theTransform.position;
		newPosition.y = floorY - tree3Height / 2f + tree2Height;
		base.gameObject.transform.position = newPosition;
		CapsuleCollider treeCollider = base.gameObject.GetComponent<CapsuleCollider>();
		if (treeCollider != null)
		{
			float treeHeight = treeCollider.height;
			treeCollider.enabled = true;
		}
		Vector3 endPosition = newPosition;
		endPosition.y = floorY + tree3Height / 2f + treeAnimationOffset;
		GHTool.MoveTo(base.gameObject, endPosition, moveTime - holdTime);
		if (moveTreeSound != null)
		{
			GHTool.PlaySound(moveTreeSound, theTransform.position);
		}
		yield return new WaitForSeconds(moveTime - holdTime + treeAnimationOffsetTime);
		endPosition.y -= treeAnimationOffset;
		GHTool.MoveTo(base.gameObject, endPosition, treeAnimationOffsetTime);
	}

	protected virtual IEnumerator BurnTree(float destoryPSStart)
	{
		yield return new WaitForSeconds(destoryPSStart);
		damage = burningDamage;
		coinsPerHit = burningCoinsPerHit;
		woundID = WoundID.Burn;
		explosionSounds = burnHitSound;
		bossHitCoolDownTime = burnHitCoolDownTime;
		hasCollided = false;
		if (destroyTreeSound != null)
		{
			GHTool.PlaySound(destroyTreeSound, theTransform.position);
		}
		if (destroyTreePSPrefab != null)
		{
			PlayScene.instance.InstantiateManagedGO(destroyTreePSPrefab, theTransform.position, Quaternion.identity);
		}
	}
}
