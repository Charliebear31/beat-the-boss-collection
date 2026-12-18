using System.Collections;
using UnityEngine;

public class SnowmanWeaponScript : GrenadeWeaponScript
{
	public GameObject sparks;

	public int SnowballsToSpawn = 10;

	public GameObject SnowballPrefab;

	public GameObject CarrotPrefab;

	public Transform FuseEnd;

	public tk2dSprite[] fuse;

	private Vector3 InitPos = Vector3.zero;

	private float InitTime;

	protected override void Start()
	{
		InitPos = sparks.transform.localPosition;
		InitTime = Time.time;
		StartCoroutine(BurnFuse());
		base.Start();
	}

	protected new void Update()
	{
		sparks.transform.localPosition = Vector3.Lerp(InitPos, FuseEnd.localPosition, (Time.time - InitTime) / 3f);
		base.Update();
	}

	protected void LateUpdate()
	{
		sparks.transform.localRotation = Quaternion.Inverse(theTransform.rotation);
	}

	public override void DoExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		for (int i = 0; i < SnowballsToSpawn; i++)
		{
			Vector3 vector = Quaternion.Euler(0f, 0f, -180f * ((float)i / (float)(SnowballsToSpawn - 1))) * Vector3.left * 0.3f;
			GameObject gameObject = Object.Instantiate(SnowballPrefab, iPosition + vector, Quaternion.identity) as GameObject;
		}
		if (base.weaponLevelInInt == 1)
		{
			Vector3 vector2 = Quaternion.Euler(0f, 0f, -180f * Random.value) * Vector3.left;
			BossScript boss = PlayScene.instance.GetBoss();
			if (boss != null)
			{
				vector2 = boss.head.transform.position - iPosition;
			}
			GameObject gameObject2 = Object.Instantiate(CarrotPrefab) as GameObject;
			gameObject2.GetComponent<WeaponScript>().InitWeaponScript(iPosition + vector2.normalized * 0.3f, base.weaponLevelInInt);
		}
		base.DoExplosionWithDamage(iRadius, iPower, iUpwardMult, iPosition);
	}

	private IEnumerator BurnFuse()
	{
		float burnInterval = explosionTime / (float)fuse.Length;
		for (int i = 0; i < fuse.Length; i++)
		{
			fuse[i].color = Color.clear;
			yield return new WaitForSeconds(burnInterval);
		}
	}
}
