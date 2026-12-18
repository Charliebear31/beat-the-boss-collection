using UnityEngine;

public class SpinningBladeScript : MonoBehaviour
{
	public delegate void FlameTriggerDelegate(Collider iCollider);

	public FlameTriggerDelegate flameTriggerDelegate;

	public GameObject[] randomStreak;

	protected float steakDropChance = 0.005f;

	public GameObject explosionPrefab;

	public GameObject[] fishSteak;

	public float explosionTorque;

	public float explosionForce;

	public float explosionRadius = 2f;

	public float explosionUpwardMult = 1f;

	public bool explosionPSInFrontOfBoss = true;

	public AudioClip cuttingSound;

	private void Start()
	{
	}

	private void Update()
	{
	}

	protected void OnTriggerEnter(Collider iCollider)
	{
		if (flameTriggerDelegate != null)
		{
			flameTriggerDelegate(iCollider);
		}
	}

	protected void OnTriggerStay(Collider iCollider)
	{
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART && GameModel.IsRatedR() && !PlayScene.instance.GetBoss().IsBossDead() && GameModel.instance.CanDoBlood() && Random.value < steakDropChance)
		{
			GameObject gameObject = Object.Instantiate(randomStreak[Random.Range(0, randomStreak.Length)]);
			gameObject.transform.position = iCollider.gameObject.transform.position;
		}
		SardineGunWeaponScript component = iCollider.gameObject.GetComponent<SardineGunWeaponScript>();
		if (component != null)
		{
			Debug.Log("FISHHHH");
			component.DestroyWeapon();
			if (explosionPrefab != null)
			{
				DoExplosion(explosionPrefab, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.transform.position);
			}
			if (cuttingSound != null)
			{
				SoundManager.instance.PlaySound(cuttingSound, base.transform.position);
			}
			GameObject gameObject2 = Object.Instantiate(fishSteak[Random.Range(0, fishSteak.Length)]);
			gameObject2.transform.position = iCollider.gameObject.transform.position;
		}
	}

	protected virtual void DoExplosion(GameObject iExplosionPrefab, float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
	{
		Vector3 iPosition2 = iPosition;
		if (explosionPSInFrontOfBoss)
		{
			iPosition2.z = -0.7f;
		}
		if (iExplosionPrefab != null)
		{
			PlayScene.instance.InstantiateManagedGO(iExplosionPrefab, iPosition2, Quaternion.identity);
		}
	}
}
