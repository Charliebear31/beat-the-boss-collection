using System.Collections;
using UnityEngine;

public class BlunderbussWeaponScript : PointTowardsBossActionMeleeWeapon
{
	public GameObject handleRef;

	public GameObject BlunderMissile;

	public WeaponID[] AcceptedWeaponIDs;

	public double fireRate = 1.0;

	protected double timestamp;

	public float launchForce = 700f;

	public GameObject firePS;

	public GameObject aquiredPS;

	public GameObject Muzzle;

	public GameObject TriggerGO;

	public GameObject HammerGO;

	public int orientation = 1;

	public AudioClip GunFire;

	public AudioClip GunLoad;

	protected override void Update()
	{
		base.Update();
		if (!((double)Time.fixedTime - timestamp > fireRate))
		{
			return;
		}
		timestamp = Time.time;
		if (handleRef.GetComponent<DraggableObject>().isBeingDragged)
		{
			timestamp = Time.time;
			BossScript boss = PlayScene.instance.GetBoss();
			if (boss.transform.position.x < base.gameObject.transform.position.x)
			{
				orientation = 1;
			}
			else
			{
				orientation = -1;
			}
			GameObject gameObject = Object.Instantiate(firePS) as GameObject;
			Quaternion rotation = Muzzle.transform.rotation;
			gameObject.transform.rotation = rotation;
			gameObject.transform.position = Muzzle.transform.position;
			if (BlunderMissile != null)
			{
				Vector3 vector = Muzzle.transform.position + Muzzle.transform.rotation * Vector3.up - Muzzle.transform.position;
				Vector3 vector2 = Muzzle.transform.position + Muzzle.transform.rotation * Vector3.up - Muzzle.transform.position;
				Vector3 vector3 = Muzzle.transform.position + Muzzle.transform.rotation * Vector3.up - Muzzle.transform.position;
				vector2.y += 0.35f;
				vector3.y -= 0.37f;
				Vector3 position = Muzzle.transform.position;
				position.z = -0.54f;
				GameObject gameObject2 = WeaponManagerHandler.InstantiateWeapon(BlunderMissile, isPermanent: false);
				SetLayers(gameObject2, 19);
				gameObject2.transform.rotation = Muzzle.transform.rotation;
				AutoDestroyObject autoDestroyObject = gameObject2.AddComponent<AutoDestroyObject>();
				autoDestroyObject.destroyTime = 2f;
				gameObject2.GetComponent<WeaponScript>().InitWeaponScript(position, base.weaponLevelInInt);
				gameObject2.rigidbody.AddForce(vector.normalized * launchForce, ForceMode.Acceleration);
				if (base.weaponLevelInInt > 0)
				{
					GameObject gameObject3 = WeaponManagerHandler.InstantiateWeapon(BlunderMissile, isPermanent: false);
					SetLayers(gameObject3, 19);
					gameObject3.transform.rotation = Muzzle.transform.rotation;
					AutoDestroyObject autoDestroyObject2 = gameObject3.AddComponent<AutoDestroyObject>();
					autoDestroyObject2.destroyTime = 10f;
					gameObject3.GetComponent<WeaponScript>().InitWeaponScript(position, base.weaponLevelInInt);
					gameObject3.rigidbody.AddForce(vector2.normalized * launchForce, ForceMode.Acceleration);
					GameObject gameObject4 = WeaponManagerHandler.InstantiateWeapon(BlunderMissile, isPermanent: false);
					SetLayers(gameObject4, 19);
					gameObject4.transform.rotation = Muzzle.transform.rotation;
					AutoDestroyObject autoDestroyObject3 = gameObject4.AddComponent<AutoDestroyObject>();
					autoDestroyObject3.destroyTime = 10f;
					gameObject4.GetComponent<WeaponScript>().InitWeaponScript(position, base.weaponLevelInInt);
					gameObject4.rigidbody.AddForce(vector3.normalized * launchForce, ForceMode.Acceleration);
				}
				ResetDestroyTimer();
			}
			AnimateFiring();
			base.rigidbody.AddRelativeForce(new Vector3(-300f, -500f, 0f));
			GHTool.PlaySound(GunFire, base.transform.position, 1f);
			ResetDestroyTimer();
		}
		if (base.transform.position.y < -5f)
		{
			DestroyWeapon();
		}
	}

	private void SetLayers(GameObject obj, int layerNum)
	{
		if (null == obj)
		{
			return;
		}
		obj.layer = layerNum;
		foreach (Transform item in obj.transform)
		{
			if (!(null == item))
			{
				SetLayers(item.gameObject, layerNum);
			}
		}
	}

	private void AnimateFiring()
	{
		StartCoroutine(AnimateMagnumTrigger());
		StartCoroutine(AnimateMagnumHammer());
	}

	private IEnumerator AnimateMagnumTrigger()
	{
		if (TriggerGO != null)
		{
			float rotateAmount = -10f;
			if (orientation == -1)
			{
				rotateAmount = 10f;
			}
			GHTool.RotateTo(TriggerGO, new Vector3(0f, 0f, rotateAmount), 0.2f);
			yield return new WaitForSeconds(0.02f);
			GHTool.RotateTo(TriggerGO, new Vector3(0f, 0f, 0f), 0.2f);
		}
	}

	private IEnumerator AnimateMagnumHammer()
	{
		if (HammerGO != null)
		{
			float rotateAmount = 10f;
			if (orientation == -1)
			{
				rotateAmount = 10f;
			}
			GHTool.RotateTo(HammerGO, new Vector3(0f, 0f, rotateAmount), 0.1f);
			yield return new WaitForSeconds(0.03f);
			GHTool.RotateTo(HammerGO, new Vector3(0f, 0f, 0f), 0.1f);
		}
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (handleRef.GetComponent<DraggableObject>().isBeingDragged)
		{
			return;
		}
		WeaponScript component = collision.gameObject.GetComponent<WeaponScript>();
		if (!(component != null))
		{
			return;
		}
		MonoBehaviour.print("was hit by a weapon!");
		bool flag = false;
		for (int i = 0; i < AcceptedWeaponIDs.Length; i++)
		{
			if (component.weaponID == AcceptedWeaponIDs[i])
			{
				flag = true;
			}
		}
		if (flag)
		{
			BlunderMissile = GetWeaponPrefab(component.gameObject);
			GameObject gameObject = Object.Instantiate(aquiredPS) as GameObject;
			Quaternion rotation = Muzzle.transform.rotation;
			gameObject.transform.rotation = rotation;
			gameObject.transform.position = Muzzle.transform.position;
			GHTool.PlaySound(GunLoad);
			Object.Destroy(collision.gameObject);
		}
	}

	public static GameObject GetWeaponPrefab(GameObject iGO)
	{
		string text = iGO.name;
		string empty = string.Empty;
		GameObject gameObject = null;
		if (text.Contains("("))
		{
			int length = text.IndexOf("(");
			empty = "Weapons/" + text.Substring(0, length);
		}
		else
		{
			empty = "Weapons/" + text;
		}
		return Resources.Load(empty) as GameObject;
	}
}
