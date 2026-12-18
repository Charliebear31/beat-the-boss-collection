using System.Collections;
using UnityEngine;

public class DrumCymbalWeaponScript : WeaponScript
{
	public float[] inTime;

	public float[] inPauseTime;

	public float[] outTime;

	public float[] outPauseTime;

	public GameObject left;

	public GameObject right;

	public ParticleEmitter soundWave;

	public AudioClip[] hitSounds;

	private Vector3 leftOrigin;

	private Vector3 rightOrigin;

	private bool allowHit;

	protected override void Start()
	{
		base.Start();
		leftOrigin = left.transform.localPosition;
		rightOrigin = right.transform.localPosition;
		base.transform.rotation = Quaternion.identity;
		StartCoroutine(HitCycle());
	}

	private IEnumerator HitCycle()
	{
		GHTool.MoveTo(left, Vector3.left * 0.17f, inTime[base.weaponLevelInInt]);
		GHTool.MoveTo(right, Vector3.right * 0.17f, inTime[base.weaponLevelInInt]);
		yield return new WaitForSeconds(inTime[base.weaponLevelInInt]);
		allowHit = true;
		GHTool.PlaySound(hitSounds, base.gameObject.transform.position);
		soundWave.Emit(15);
		yield return new WaitForSeconds(inPauseTime[base.weaponLevelInInt]);
		allowHit = false;
		GHTool.MoveTo(left, leftOrigin, outTime[base.weaponLevelInInt]);
		GHTool.MoveTo(right, rightOrigin, outTime[base.weaponLevelInInt]);
		yield return new WaitForSeconds(outTime[base.weaponLevelInInt] + outPauseTime[base.weaponLevelInInt]);
		Object.Destroy(base.gameObject);
	}

	protected void OnTriggerEnter(Collider icollider)
	{
		if (allowHit)
		{
			DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, icollider.transform.position);
			if (icollider.tag == "BodyPart")
			{
				SendBossDamage(icollider.GetComponent<BodyPart>());
			}
			allowHit = false;
		}
	}

	protected void OnTriggerStay(Collider icollider)
	{
		OnTriggerEnter(icollider);
	}
}
