using System.Collections;
using UnityEngine;

public class StickyBombWeaponScript : GrenadeWeaponScript
{
	public const float BEEP_BEEP_SOUND_TIME = 0.5f;

	public AudioClip beepSound;

	protected bool hasBeepBeep;

	protected bool hasAttached;

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
		if (hasAttached && !hasBeepBeep)
		{
			float num = explosionTime - explosionTimer;
			if (num < 0.5f)
			{
				GHUtility.PlaySound(beepSound, base.gameObject.transform.position, 0.5f);
				hasBeepBeep = true;
			}
		}
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		StickyBombWeaponScript component = collision.gameObject.GetComponent<StickyBombWeaponScript>();
		if (!hasAttached && component == null)
		{
			if (collision.gameObject.tag != "Wall")
			{
				hasAttached = true;
				base.gameObject.transform.parent = collision.transform;
				GHUtility.PlaySound(collideBossSounds, base.transform.position, 0.7f);
				StartCoroutine(MakeWeaponLight());
				Object.Destroy(base.rigidbody);
			}
			else
			{
				GHUtility.PlaySound(Sound.soundImpact9, base.transform.position, 1f);
			}
		}
	}

	protected IEnumerator MakeWeaponLight()
	{
		yield return new WaitForSeconds(0.1f);
		Object.Destroy(base.gameObject.collider);
	}
}
