using System.Collections;
using UnityEngine;

public class IceGunSpikeScript : MonoBehaviour
{
	public float damage = 1f;

	public float cooldown = 0.5f;

	public float coinsPerHit = 1f;

	public GameObject hitPS;

	private tk2dSprite sprite;

	private Color COLOR_INVISIBLE = new Color(1f, 1f, 1f, 0f);

	private static float hitTimer;

	private static BossScript boss;

	protected void Start()
	{
		base.collider.enabled = false;
		Vector3 position = base.transform.position;
		position.z = -0.54f;
		base.transform.position = position;
		string text = base.transform.parent.name;
		float zAngle = 0f;
		if (text.Contains("LeftWall"))
		{
			zAngle = 270f;
		}
		else if (text.Contains("RightWall"))
		{
			zAngle = 90f;
		}
		else if (text.Contains("TopWall"))
		{
			zAngle = 180f;
		}
		else
		{
			base.transform.position += new Vector3(0f, -0.1f, 0f);
		}
		base.transform.Rotate(0f, 0f, zAngle);
		sprite = GetComponent<tk2dSprite>();
		if (sprite == null)
		{
			Object.Destroy(base.gameObject);
		}
		sprite.color = COLOR_INVISIBLE;
		StartCoroutine(startCountdown());
		StartCoroutine(startAnimation());
	}

	protected IEnumerator startAnimation()
	{
		GHTool.FadeTo(base.gameObject, 1f, 0.5f);
		GHTool.ScaleTo(base.gameObject, Vector3.one * Random.Range(1.2f, 1.5f), 1f);
		yield return new WaitForSeconds(0.5f);
		base.collider.enabled = true;
	}

	protected IEnumerator startCountdown()
	{
		yield return new WaitForSeconds(10f);
		GHTool.FadeTo(base.gameObject, 0f, 0.5f);
		yield return new WaitForSeconds(0.5f);
		Object.Destroy(base.gameObject);
	}

	protected void OnTriggerEnter(Collider iCollider)
	{
		if (!(iCollider.tag == GHConst.TAG_BODY_PART) || !(Time.time - cooldown > hitTimer))
		{
			return;
		}
		hitTimer = Time.time;
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		else if (!boss.IsBossDead())
		{
			boss.body.rigidbody.AddForce(base.transform.up * 400f, ForceMode.Acceleration);
			boss.AttackBoss(damage, coinsPerHit, WoundID.None, WeaponID.IceGun, boss.body);
			if (Random.value < 0.5f)
			{
				boss.PlayOuchAction();
			}
		}
	}

	protected void OnTriggerStay(Collider iCollider)
	{
		if (!(iCollider.tag == GHConst.TAG_BODY_PART) || !(Time.time - cooldown > hitTimer))
		{
			return;
		}
		hitTimer = Time.time;
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		else if (!boss.IsBossDead())
		{
			boss.body.rigidbody.AddForce(base.transform.up * 400f, ForceMode.Acceleration);
			boss.AttackBoss(damage, coinsPerHit, WoundID.None, WeaponID.IceGun, boss.body);
			if (Random.value < 0.5f)
			{
				boss.PlayOuchAction();
			}
			if (hitPS != null)
			{
				PlayScene.instance.InstantiateManagedGO(hitPS, iCollider.transform.position, Quaternion.identity);
			}
		}
	}
}
