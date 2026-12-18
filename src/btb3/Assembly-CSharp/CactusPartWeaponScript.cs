using System;
using UnityEngine;

public class CactusPartWeaponScript : TubeManArmWeaponScript
{
	public GameObject[] prefabRemains;

	public CactusWeaponScript cactusWeapon;

	protected override void Start()
	{
		base.Start();
		if (cactusWeapon != null)
		{
			base.weaponLevelInInt = cactusWeapon.weaponLevelInInt;
		}
	}

	protected new void OnTriggerEnter(Collider iCollision)
	{
		if (hitCooldown || !(iCollision.gameObject.tag == GHConst.TAG_BODY_PART))
		{
			return;
		}
		GameObject explosionPrefabOnBoss = GetExplosionPrefabOnBoss();
		SoundManager.instance.PlaySound(collideBossSounds, iCollision.transform.position);
		if (cactusWeapon != null)
		{
			cactusWeapon.PublicDoExplosion(explosionPrefabOnBoss, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
		}
		if ((double)UnityEngine.Random.value < 0.25)
		{
			float randomScale = 1f;
			float randomPos = 0.2f;
			if (iCollision.gameObject.name == "head")
			{
				ShowFruitRemains(prefabRemains, iCollision.gameObject.transform.position, iCollision.gameObject.gameObject, randomScale, randomPos);
			}
		}
	}

	protected virtual void ShowFruitRemains(GameObject[] iRemains, Vector3 iPos, GameObject iObjectToAttach, float randomScale, float randomPos)
	{
		if (iRemains != null && iRemains.Length != 0)
		{
			Vector3 position = new Vector3(UnityEngine.Random.Range(iPos.x - randomPos, iPos.x + randomPos), UnityEngine.Random.Range(iPos.y - randomPos, iPos.y + randomPos), -1.51026f);
			int num = (int)((float)iRemains.Length * UnityEngine.Random.value);
			GameObject gameObject = UnityEngine.Object.Instantiate(iRemains[num], position, Quaternion.identity);
			float num2 = UnityEngine.Random.value * 360f;
			float num3 = position.x - iPos.x;
			float num4 = position.y - iPos.y;
			float num5 = Mathf.Sqrt(num3 * num3 + num4 * num4);
			num2 = Mathf.Asin(num4 / num5) * 180f / (float)Math.PI - 90f;
			gameObject.transform.Rotate(Vector3.forward, num2);
			gameObject.transform.parent = iObjectToAttach.transform;
		}
	}
}
