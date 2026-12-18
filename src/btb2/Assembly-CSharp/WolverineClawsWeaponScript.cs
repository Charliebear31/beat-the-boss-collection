using UnityEngine;

public class WolverineClawsWeaponScript : WeaponScript
{
	public GameObject clawCut;

	public GameObject clawCenter;

	public AudioClip[] slashSounds;

	private float hitTime = 0.25f;

	private float currentTime;

	private bool canHit;

	protected override void Start()
	{
		base.Start();
		Quaternion identity = Quaternion.identity;
		GameObject gameObject = Object.Instantiate(clawCut) as GameObject;
		Vector3 zero = Vector3.zero;
		float num = Random.Range(30, 50);
		gameObject.transform.position = clawCenter.transform.position + Vector3.up;
		if ((double)Random.value > 0.5)
		{
			zero.z = 0f - num;
			gameObject.transform.position += Vector3.right;
		}
		else
		{
			zero.z = 40 + Random.Range(0, 10);
			gameObject.transform.position += Vector3.left;
		}
		identity.eulerAngles = zero;
		gameObject.transform.rotation = identity;
		gameObject.GetComponent<ParticleSystem>().Play();
		GHTool.PlaySound(slashSounds, gameObject.transform.position);
	}

	protected override void Update()
	{
		base.Update();
		currentTime += Time.deltaTime;
		if (currentTime > hitTime)
		{
			canHit = true;
			currentTime = -100f;
		}
	}

	protected void OnTriggerEnter(Collider icollider)
	{
		if (canHit && icollider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			SendBossDamage(icollider.gameObject.GetComponent<BodyPart>());
			AddForceAndTorque(explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.transform.position);
			canHit = false;
		}
	}

	protected void OnTriggerStay(Collider icollider)
	{
		OnTriggerEnter(icollider);
	}
}
