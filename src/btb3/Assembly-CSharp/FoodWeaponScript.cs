using System.Collections;
using UnityEngine;

public class FoodWeaponScript : WeaponScript
{
	public bool destoryOnHit = true;

	public float velocityToExplode = 20f;

	public GameObject[] prefabRemainsOnHead;

	public GameObject[] prefabRemainsOnBody;

	public GameObject[] prefabRemainsOnOther;

	public bool canAddRemainsToWall;

	public bool canExplodeMultipleTimes;

	public bool chewingEnabled;

	protected const float DRAG_WAIT_TIME = 0.8f;

	protected override void Start()
	{
		base.Start();
		DraggableObject component = base.gameObject.GetComponent<DraggableObject>();
		if (component != null)
		{
			component.isDraggable = false;
			StartCoroutine(WaitAndEnableDragging(0.8f, component));
		}
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (!(sqrMagnitude >= velocityToExplode))
		{
			return;
		}
		if (collision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			if (Random.value > 0.9f)
			{
				SendBossDamage(collision, iCanSetExpression: false);
				if (!PlayScene.instance.GetBoss().IsBossDead())
				{
					PlayScene.instance.GetBoss().SetBossExpressionWithSound(BossExpression.Surprised, BossSound.Ah);
				}
			}
			else
			{
				SendBossDamage(collision);
			}
			SoundManager.instance.PlaySound(collideBossSounds, base.transform.position);
			if (explosionPSOnBossPrefab[base.weaponLevelInInt] != null)
			{
				Vector3 vector = (base.transform.position + collision.transform.position) / 2f;
				vector.z = -0.7f;
				DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.transform.position);
			}
			float randomScale = 1f;
			float randomPos = 0.1f;
			if (collision.gameObject.name == "head")
			{
				ShowFruitRemains(prefabRemainsOnHead, collision.gameObject.transform.position, collision.gameObject, randomScale, randomPos);
			}
			else
			{
				randomScale = 0.5f;
				randomPos = 0.05f;
				ShowFruitRemains(prefabRemainsOnBody, collision.gameObject.transform.position, collision.gameObject, randomScale, randomPos);
			}
			if ((double)Random.value <= 0.33 && chewingEnabled)
			{
				BossScript boss = PlayScene.instance.GetBoss();
				if (boss != null)
				{
					boss.PlayChewingAction(3);
				}
			}
			if (destoryOnHit)
			{
				DestroyWeapon();
			}
			else if (!canExplodeMultipleTimes)
			{
				velocityToExplode = 100000f;
			}
		}
		else
		{
			SoundManager.instance.PlaySound(collideWallSounds, base.transform.position);
			if (explosionPSOnBossPrefab[base.weaponLevelInInt] != null)
			{
				Vector3 vector2 = (base.transform.position + collision.transform.position) / 2f;
				vector2.z = -0.7f;
				DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.transform.position);
			}
			if (prefabRemainsOnOther != null && prefabRemainsOnOther.Length >= 1)
			{
				CreateRemains(collision.gameObject, base.transform.position, prefabRemainsOnOther[Random.Range(0, prefabRemainsOnOther.Length)]);
			}
		}
		if (destoryOnHit)
		{
			DestroyWeapon();
		}
		else if (!canExplodeMultipleTimes)
		{
			velocityToExplode = 100000f;
		}
	}

	protected virtual void ShowFruitRemains(GameObject[] iRemains, Vector3 iPos, GameObject iObjectToAttach, float randomScale, float randomPos)
	{
		if (iRemains != null && iRemains.Length != 0)
		{
			Vector3 position = new Vector3(Random.Range(iPos.x - randomPos, iPos.x + randomPos), Random.Range(iPos.y - randomPos, iPos.y + randomPos), -0.51026f);
			int num = (int)((float)iRemains.Length * Random.value);
			GameObject gameObject = Object.Instantiate(iRemains[num], position, Quaternion.identity);
			float angle = Random.value * 360f;
			gameObject.transform.Rotate(Vector3.forward, angle);
			gameObject.transform.parent = iObjectToAttach.transform;
		}
	}

	private IEnumerator WaitAndEnableDragging(float seconds, DraggableObject dragScript)
	{
		yield return new WaitForSeconds(seconds);
		dragScript.isDraggable = true;
	}
}
